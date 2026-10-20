"""Build and exercise immutable, distinct native development packages: A -> B -> A."""
import argparse, hashlib, io, json, os, platform, queue, re, socket, stat, subprocess, threading, time, urllib.request, uuid, zipfile
from pathlib import Path
import xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[2]
BASELINE='2c98fc8f7709c742e9401b557fc78af9687fad6a'

def filesystem_path(path):
    value=os.path.abspath(path)
    if os.name=='nt' and not value.startswith('\\\\?\\'):
        value='\\\\?\\UNC\\'+value[2:] if value.startswith('\\\\') else '\\\\?\\'+value
    return Path(value)
def sha(path):return hashlib.sha256(filesystem_path(path).read_bytes()).hexdigest()
def inspect_package(path,expected_hash,version,source):
    if not isinstance(source,str) or re.fullmatch('[0-9a-fA-F]{40}',source) is None:raise ValueError('A full source revision is required')
    if sha(path)!=expected_hash:raise ValueError('Package SHA-256 mismatch: '+str(path))
    with zipfile.ZipFile(path) as archive:
        names=[n for n in archive.namelist() if n.endswith('.nuspec')]
        if len(names)!=1 or archive.getinfo(names[0]).file_size>1024*1024:raise ValueError('Invalid package metadata')
        metadata=ET.fromstring(archive.read(names[0])).find('{*}metadata')
        if metadata is None:raise ValueError('Missing package metadata')
        if metadata.findtext('{*}id')!='DocForge.Cli' or metadata.findtext('{*}version')!=version:raise ValueError('Unexpected package identity/version')
        repository=metadata.find('{*}repository')
        if repository is None or repository.get('commit')!=source:raise ValueError('Package source revision mismatch')
    return {'version':version,'sourceRevision':source,'sha256':expected_hash,'path':str(path)}
def validate_pair(a,b):
    if a['version']==b['version'] or a['sha256']==b['sha256'] or a['sourceRevision']==b['sourceRevision']:raise ValueError('Two distinct versions, packages and source revisions are required')

def verify_installed_payload(tools,package):
    installed=list(filesystem_path(tools/'.store/docforge.cli'/package['version']).rglob('DocForge.Cli.dll'))
    if len(installed)!=1:raise ValueError('Cannot identify the installed tool payload')
    base=installed[0].parent.resolve()
    with zipfile.ZipFile(package['path']) as archive:
        mains=[n for n in archive.namelist() if n.endswith('/DocForge.Cli.dll')]
        if len(mains)!=1:raise ValueError('Cannot identify packaged CLI payload')
        prefix=mains[0].rsplit('/',1)[0]+'/'
        for item in archive.infolist():
            if item.is_dir() or not item.filename.startswith(prefix):continue
            path=(base/item.filename[len(prefix):]).resolve()
            if not path.is_relative_to(base) or not filesystem_path(path).is_file() or sha(path)!=hashlib.sha256(archive.read(item)).hexdigest():raise ValueError('Installed payload differs from immutable package: '+item.filename)

def authored_snapshot(project):
    return {p.relative_to(project).as_posix():sha(p) for p in sorted(project.rglob('*')) if p.is_file() and p.relative_to(project).parts[0] not in ('_site','.docforge') and not p.name.endswith('.docforge.lock')}

def exercise(directory,baseline):
    directory=directory.resolve();directory.mkdir(parents=True,exist_ok=False)
    report={'schemaVersion':1,'outcome':'failed','platform':platform.platform(),'steps':[],'packages':[],'stages':[], 'scope':'Controlled native schema-1 development-candidate compatibility; no claim for arbitrary or released version pairs.'}
    def run(args,cwd=ROOT,timeout=240,environment=None):
        result=subprocess.run([str(a) for a in args],cwd=cwd,text=True,capture_output=True,timeout=timeout,env={**os.environ,**(environment or {})})
        report['steps'].append({'command':[str(a) for a in args],'exitCode':result.returncode,'stdout':result.stdout,'stderr':result.stderr})
        if result.returncode:raise RuntimeError(result.stdout+'\n'+result.stderr)
        return result.stdout.strip()
    try:
        if run(['git','status','--porcelain']):raise ValueError('Candidate source must be a clean committed worktree')
        candidate=run(['git','rev-parse','HEAD']);baseline=run(['git','rev-parse','--verify','--end-of-options',baseline+'^{commit}'])
        if candidate==baseline:raise ValueError('Baseline and candidate source revisions must differ')
        feed=directory/'feed';feed.mkdir();sources=[]
        # Compile both candidates from committed archives, never mutable live source files.
        for name,revision in (('baseline-source',baseline),('candidate-source',candidate)):
            source=directory/name;source.mkdir()
            archived=subprocess.check_output(['git','archive','--format=zip',revision],cwd=ROOT)
            with zipfile.ZipFile(io.BytesIO(archived)) as archive:
                for item in archive.infolist():
                    if '\\' in item.filename or not (source/item.filename).resolve().is_relative_to(source) or stat.S_ISLNK(item.external_attr>>16):raise ValueError('Unsafe archived source path')
                archive.extractall(source)
            sources.append((source,revision))
        for root,revision in sources:
            run(['dotnet','pack','src/DocForge.Cli/DocForge.Cli.csproj','-c','Release','--disable-build-servers','-m:1','-o',feed,'-p:RepositoryCommit='+revision,'-p:SourceRevisionId='+revision],cwd=root)
        packages=[]
        for path in sorted(feed.glob('*.nupkg')):
            with zipfile.ZipFile(path) as archive:
                metadata=ET.fromstring(archive.read(next(n for n in archive.namelist() if n.endswith('.nuspec')))).find('{*}metadata')
                packages.append(inspect_package(path,sha(path),metadata.findtext('{*}version'),metadata.find('{*}repository').get('commit')))
        if len(packages)!=2:raise ValueError('Expected exactly two package artifacts')
        a=next(p for p in packages if p['sourceRevision']==baseline);b=next(p for p in packages if p['sourceRevision']==candidate);validate_pair(a,b);report['packages']=[a,b]
        config=directory/'nuget.config';config.write_text('<configuration><packageSources><clear/></packageSources></configuration>')
        tools=directory/'installed-tool';project=directory/'authored-project';project.mkdir()
        shim=tools/('docforge.exe' if os.name=='nt' else 'docforge')
        common=['--tool-path',tools,'--configfile',config,'--add-source',feed,'--no-http-cache']
        authored=None
        for index,package in enumerate((a,b,a)):
            verb='install' if index==0 else 'update'
            args=['dotnet','tool',verb,'DocForge.Cli',*common,'--version',package['version']]
            if index==2:args+=['--allow-downgrade']
            run(args,cwd=directory,environment={'NUGET_PACKAGES':str(directory/'nuget-cache')})
            verify_installed_payload(tools,package)
            if run([shim,'--version'],cwd=project)!=package['version']:raise ValueError('Installed runtime version does not match package')
            if index==0:run([shim,'init'],cwd=project)
            hashes=authored_snapshot(project)
            if authored is None:authored=hashes
            if hashes!=authored:raise ValueError('Authored bytes changed during installation/upgrade/rollback')
            first=json.loads(run([shim,'build','--strict','--diagnostics','json'],cwd=project));warm=json.loads(run([shim,'build','--strict','--diagnostics','json'],cwd=project))
            if first['outcome']!='success' or first['cacheHits']!=0 or warm['cacheHits']!=warm['pages']:raise ValueError('Expected cold cross-version rebuild and complete same-version reuse')
            receipt=json.loads((project/'_site/_docforge/receipt.json').read_text())
            if receipt['engine']!=package['version']:raise ValueError('Published receipt reports the wrong engine')
            manifest=json.loads((project/'.docforge/cache/render-manifest.json').read_text())
            if manifest['engine']!=package['version']:raise ValueError('Render cache did not adopt the current version')
            with socket.socket() as listener:listener.bind(('127.0.0.1',0));port=listener.getsockname()[1]
            process=subprocess.Popen([str(shim),'serve','--port',str(port),'--diagnostics','json'],cwd=project,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
            lines=queue.Queue();out_thread=threading.Thread(target=lambda stream,target:[target.put(line) for line in stream],args=(process.stdout,lines),daemon=True);out_thread.start()
            errors=[];err_thread=threading.Thread(target=lambda stream,target:target.extend(stream.readlines()),args=(process.stderr,errors),daemon=True);err_thread.start()
            try:
                deadline=time.monotonic()+30;url=None
                while time.monotonic()<deadline:
                    try:event=json.loads(lines.get(timeout=1))
                    except queue.Empty:
                        if process.poll() is not None:raise RuntimeError('Preview stopped: '+''.join(errors))
                        continue
                    if event.get('type')=='ready':url=event['payload']['url'];break
                if url is None:raise TimeoutError('Preview readiness deadline exceeded')
                with urllib.request.build_opener(urllib.request.ProxyHandler({})).open(url,timeout=10) as response:
                    if response.status!=200 or b'Example manual' not in response.read():raise ValueError('Preview did not serve the authored manual')
            finally:
                process.kill();process.wait(timeout=15);out_thread.join(timeout=5);err_thread.join(timeout=5);process.stdout.close();process.stderr.close()
            after=authored_snapshot(project)
            if after!=authored:raise ValueError('Authored bytes changed during build/preview')
            report['stages'].append({'installedPayloadVerified':True,'action':('install-A','upgrade-B','rollback-A')[index],'version':package['version'],'firstBuild':first,'warmBuild':warm,'preview':'HTTP 200, authored content verified; process terminated after probe','authoredSha256':after,'publishedEngine':receipt['engine'],'cacheEngine':manifest['engine']})
        for package in report['packages']:
            if sha(Path(package['path']))!=package['sha256']:raise ValueError('Package bytes changed during acceptance')
        report['outcome']='passed'
    except Exception as error:
        report['error']=str(error);raise
    finally:
        (directory/'acceptance.json').write_text(json.dumps(report,indent=2)+'\n')
    print(json.dumps({'outcome':report['outcome'],'platform':report['platform'],'versions':[p['version'] for p in report['packages']],'report':str(directory/'acceptance.json')}))

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--baseline-ref',default=BASELINE);parser.add_argument('--directory',type=Path,default=ROOT/'build/release-pair'/uuid.uuid4().hex);args=parser.parse_args();exercise(args.directory,args.baseline_ref)
