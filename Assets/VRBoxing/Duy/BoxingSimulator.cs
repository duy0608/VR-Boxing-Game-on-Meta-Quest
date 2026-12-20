using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace VRBoxing.Duy
{
    // Local poses in the same tracking space used by the headset and both gloves.
    [StructLayout(LayoutKind.Explicit, Size = 32)]
    internal struct BoxingPoseState : IInputStateTypeInfo
    {
        public FourCC format => new FourCC('B', 'O', 'X', 'R');
        [FieldOffset(0), InputControl(layout = "Vector3")] public Vector3 position;
        [FieldOffset(12), InputControl(layout = "Quaternion")] public Quaternion rotation;
        [FieldOffset(28), InputControl(layout = "Button", bit = 0)] public uint tracked;
    }

    [InputControlLayout(stateType = typeof(BoxingPoseState))]
    internal sealed class BoxingPoseDevice : InputDevice { }

    internal sealed class BoxingSimulator : System.IDisposable
    {
        private readonly InputDevice[] devices = new InputDevice[3];
        private readonly Vector3[] offsets = new Vector3[3], angles = new Vector3[3], hands = new Vector3[3];
        private readonly float[] extendUntil = new float[3];
        private readonly bool[] moving = new bool[3];
        private float crouch, cover, lean;
        public float Reach(int i) => Mathf.InverseLerp(.36f, .68f, hands[i].z);
        public int Selected { get; private set; }
        public bool Moving(int index) => moving[index];

        public static void Bind(InputActionMap map)
        {
            InputSystem.RegisterLayout<BoxingPoseDevice>();
            void Add(string prefix, string usage)
            {
                string path = "<BoxingPoseDevice>{" + usage + "}/";
                map.FindAction(prefix + "Position", true).AddBinding(path + "position");
                map.FindAction(prefix + "Rotation", true).AddBinding(path + "rotation");
                map.FindAction(prefix + "Tracked", true).AddBinding(path + "tracked");
            }
            Add("Head", "Head");
            Add("Left", "LeftHand");
            Add("Right", "RightHand");
        }

        public BoxingSimulator()
        {
            for (int i = 0; i < devices.Length; i++)
            {
                devices[i] = InputSystem.AddDevice<BoxingPoseDevice>();
                InputSystem.SetDeviceUsage(devices[i], i == 0 ? "Head" : i == 1 ? "LeftHand" : "RightHand");
            }
            Reset();
            Send(0, Vector3.up * 1.68f, Quaternion.identity);
            for (int i = 1; i <= 2; i++) Send(i, Vector3.up * 1.68f + Rest(i), Quaternion.identity);
        }

        public void Dispose()
        {
            foreach (var device in devices)
                if (device.added) InputSystem.RemoveDevice(device);
        }

        private static Vector3 Rest(int i) => new Vector3(i == 1 ? -.195f : .195f, -.19f, .29f);

        public void Reset()
        {
            Selected = 0;
            crouch = cover = lean = 0f;
            for (int i = 0; i < 3; i++)
            {
                offsets[i] = angles[i] = Vector3.zero;
                hands[i] = Rest(i);
                extendUntil[i] = 0f;
                moving[i] = false;
            }
        }

        private void Send(int i, Vector3 position, Quaternion rotation)
        {
            var state = new BoxingPoseState { position = position, rotation = rotation, tracked = 1 };
            InputState.Change(devices[i], ref state);
        }

        public Vector2 Tick(Keyboard keys, Mouse mouse, ref float yaw, ref float pitch)
        {
            float dt = Time.unscaledDeltaTime;
            if (keys != null)
            {
                if (keys.rKey.wasPressedThisFrame) { Reset(); pitch = yaw = 0f; }
                if (keys.tabKey.wasPressedThisFrame) Selected = (Selected + 1) % 3;
                if (keys.digit1Key.wasPressedThisFrame) Selected = 0;
                if (keys.digit2Key.wasPressedThisFrame) Selected = 1;
                if (keys.digit3Key.wasPressedThisFrame) Selected = 2;
                if (keys.jKey.wasPressedThisFrame) extendUntil[1] = Time.unscaledTime + .16f;
                if (keys.kKey.wasPressedThisFrame) extendUntil[2] = Time.unscaledTime + .16f;
            }
            Vector2 delta = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            if (Selected == 0)
            {
                yaw = Mathf.Repeat(yaw + delta.x * .14f + 180f, 360f) - 180f;
                pitch = Mathf.Clamp(pitch - delta.y * .14f, -65f, 65f);
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) extendUntil[1] = Time.unscaledTime + .16f;
                if (mouse != null && mouse.rightButton.wasPressedThisFrame) extendUntil[2] = Time.unscaledTime + .16f;
            }
            else if (mouse != null)
            {
                if (mouse.rightButton.isPressed) angles[Selected] += new Vector3(-delta.y, delta.x, 0f) * .36f;
                else offsets[Selected] += new Vector3(delta.x, delta.y, 0f) * .002f;
                offsets[Selected].z += Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f) * .06f;
                Vector3 p = Rest(Selected) + offsets[Selected];
                p.x = Mathf.Clamp(p.x, -.56f, .56f);
                p.y = Mathf.Clamp(p.y, -.72f, .28f);
                p.z = Mathf.Clamp(p.z, .11f, .68f);
                offsets[Selected] = p - Rest(Selected);
            }

            bool guard = keys != null && keys.shiftKey.isPressed;
            cover = Mathf.MoveTowards(cover, guard ? 1f : 0f, dt * 6f);
            crouch = Mathf.MoveTowards(crouch, keys != null && keys.cKey.isPressed ? 1f : 0f, dt * 3.5f);
            float shift = keys == null ? 0f : keys.eKey.ReadValue() - keys.qKey.ReadValue();
            lean = Mathf.MoveTowards(lean, shift * .16f, dt * .88f);
            Vector3 head = Vector3.right * lean + Vector3.up * (1.68f - crouch * (PlayerTracking.CrouchDrop + .31f * Mathf.InverseLerp(24f, 58f, pitch)));
            Quaternion view = Quaternion.Euler(pitch, 0f, 0f);
            Send(0, head, view);
            for (int i = 1; i <= 2; i++)
            {
                float side = i == 1 ? -1f : 1f;
                bool jab = Time.unscaledTime < extendUntil[i];
                bool push = i == Selected && mouse != null && mouse.leftButton.isPressed;
                Vector3 target = Vector3.Lerp(Rest(i) + offsets[i], new Vector3(side * .168f, -.064f, .32f), cover);
                if (push) target.z = .68f;
                if (jab) target = new Vector3(side * .025f, -.025f, .68f);
                target = Vector3.ClampMagnitude(target, .73f);
                Vector3 previous = hands[i];
                hands[i] = Vector3.MoveTowards(previous, target, dt * (jab || push ? 5.2f : 3.65f));
                moving[i] = jab || push || (i == Selected && cover == 0f && hands[i] != previous);
                Quaternion pose = Quaternion.Euler(-25f - cover * 34f, -side * 10f, -side * 10f);
                pose = Quaternion.Slerp(pose, Quaternion.identity, Reach(i));
                Send(i, head + view * hands[i], view * pose * Quaternion.Euler(angles[i]));
            }
            return keys == null ? Vector2.zero : new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                keys.wKey.ReadValue() - keys.sKey.ReadValue());
        }
    }
}
