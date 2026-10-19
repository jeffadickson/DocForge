using System.Net;using System.Net.Sockets;using DocForge.Tests;
namespace DocForge.NUnitTests;
public sealed class PreviewFixture:IAsyncDisposable
{
 private readonly CancellationTokenSource cancel=new();private readonly Task task;
 public string Url {get;}
 private PreviewFixture(Task task,string url){this.task=task;Url=url;}
 private PreviewFixture(TestProject project,int port,TaskCompletionSource<string> ready)
 {
  Url=$"http://127.0.0.1:{port}/manual/";
  task=new PreviewServer().RunAsync(project.Load(),"127.0.0.1",port,new(ready.SetResult,(_,_)=>{},_=>{}),cancel.Token);
 }
 public static async Task<PreviewFixture> Start()
 {
  var project=new TestProject();project.Configure(c=>c["basePath"]="/manual/");
  var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
  var ready=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);var result=new PreviewFixture(project,port,ready);
  try{await ready.Task.WaitAsync(TimeSpan.FromSeconds(30));return result;}catch{await result.DisposeAsync();throw;}
 }
 public async ValueTask DisposeAsync(){cancel.Cancel();try{await task;}catch(OperationCanceledException){}cancel.Dispose();}
}
