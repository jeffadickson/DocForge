namespace DocForge.NUnitTests;
public sealed record CapturedCli(int Exit,string Output,string Error);
public static class CliCapture
{
 private static readonly object Gate=new();
 public static CapturedCli Run(params string[] args)
 {
  lock(Gate){
   var priorOut=Console.Out;var priorError=Console.Error;using var output=new StringWriter();using var error=new StringWriter();
   try{Console.SetOut(output);Console.SetError(error);int exit=DocForge.Cli.App.Main(args);return new(exit,output.ToString(),error.ToString());}
   finally{Console.SetOut(priorOut);Console.SetError(priorError);}
  }
 }
}
