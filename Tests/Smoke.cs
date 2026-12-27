using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
static class Check {
 static void Main(string[] args){
    var paths=new[]{args[0],args[1],Path.GetFullPath(Path.Combine(args[1],"../..")),AppContext.BaseDirectory};
    AssemblyLoadContext.Default.Resolving+=(ctx,id)=>{
        foreach(string path in paths){
            string file=Path.Combine(path,id.Name+".dll");
            if(File.Exists(file))return ctx.LoadFromAssemblyPath(file);
        }
        return null;
    };
    var shared=Assembly.Load("Pulsar.Shared");
    Assembly.Load("HudTests").GetType("HorizonsCompass.HudTests").GetMethod("Run").Invoke(null,null);
    var plugin=Assembly.Load("HorizonsCompass").GetType("HorizonsCompass.Plugin",true);
    var loader=Assembly.Load("Modern").GetType("Pulsar.Modern.Loader.PluginInstance",true);
    const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    var data=Activator.CreateInstance(shared.GetType("Pulsar.Shared.Data.LocalPlugin",true),true);
    var wrapper=Activator.CreateInstance(loader,flags,null,new object[]{data,plugin.Assembly,plugin},null);
    loader.GetMethod("DependencyInject",flags).Invoke(wrapper,null);
    if(!(bool)loader.GetProperty("HasConfigDialog",flags).GetValue(wrapper))throw new Exception("Pulsar settings unavailable");
    Console.WriteLine("Pulsar HasConfigDialog = true");
    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(plugin.GetNestedType("Read",BindingFlags.NonPublic).TypeHandle);
    using(var instance=(IDisposable)Activator.CreateInstance(plugin)){
        Console.WriteLine("Plugin initialized");
    }
    Console.WriteLine("Disposed");
 }
}
