using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Keen.VRage.Core.Input;
using Keen.VRage.Input;
using K = Keen.VRage.Core.Input.KeyboardInputs;

namespace HorizonsCompass {
public class KeyboardStub : DispatchProxy {
    public readonly HashSet<InputId> Pressed = new();
    public IInputDevice Keyboard;
    protected override object Invoke(MethodInfo method, object[] args) => method.Name switch {
        "get_ConnectedDevices" => new[] { Keyboard },
        "GetDigitalState" => Pressed.Contains((InputId)args[0]),
        _ => throw new NotSupportedException(method.Name)
    };
}

internal static class ShortcutTests {
    public static void Run() {
        var manager = (InputDeviceManager)RuntimeHelpers.GetUninitializedObject(typeof(InputDeviceManager));
        var devices = DispatchProxy.Create<IInputDeviceClass, KeyboardStub>();
        var keyboard = DispatchProxy.Create<IInputDevice, KeyboardStub>();
        ((KeyboardStub)devices).Keyboard = keyboard;
        var keys = ((KeyboardStub)keyboard).Pressed;
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(InputDeviceManager).GetField("_defaultDevices", flags).SetValue(manager,
            new Dictionary<GenericDeviceClass,IInputDeviceClass> { [(GenericDeviceClass)1] = devices });
        var request = typeof(Shortcuts).GetField("request", BindingFlags.Static | BindingFlags.NonPublic);
        var options = (int[])typeof(Options).GetField("values", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        void Check(int expected, params InputId[] inputs) {
            keys.Clear();
            keys.UnionWith(inputs);
            Shortcuts.Poll(manager);
            if ((int)request.GetValue(null) != expected) throw new Exception("Wrong keyboard action for " + expected);
            request.SetValue(null, 0);
        }
        Check(0, K.F8);
        Check(0, K.Control, K.H);
        Check(0, K.Shift, K.F8);
        Check(1, K.Control, K.Shift, K.F8);
        Check(0, K.Control, K.Shift, K.F8);
        Check(0);
        InputId[] shortcuts = { K.H, K.C, K.K, K.J, K.U, K.F6, K.F7, K.F9 };
        for (int i = 0; i < shortcuts.Length; i++) {
            options[13] = i;
            Check(2, K.Control, K.Shift, shortcuts[i]);
            Check(0, K.Control, K.Shift, shortcuts[i]);
            Check(0);
        }
        options[13] = 8;
        Check(0, K.Control, K.Shift, K.H);
        Check(1, K.Control, K.Shift, K.F8);
        Check(0);
        options[13] = 0;
        Console.WriteLine("Keyboard tests passed");
    }
}
}
