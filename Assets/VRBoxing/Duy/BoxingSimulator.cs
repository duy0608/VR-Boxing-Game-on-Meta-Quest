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
        private readonly InputDevice[] devices;
        private readonly MouseBoxing controls = new MouseBoxing();
        private float crouch, cover;
        public bool UsesHeadset { get; }
        public float Reach(int i) => controls.Hand(i).Extension;
        public int Selected => controls.Selected;
        public int RangeCm => Selected == 0 ? 0 : Mathf.RoundToInt(controls.Hand(Selected).Range * 100f);
        public bool Moving(int index) => controls.Hand(index).Extending;
        public int LeftSwings => controls.Left.Swings;
        public int RightSwings => controls.Right.Swings;
        public bool Guarding => controls.Guarding;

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

        public BoxingSimulator(bool usesHeadset)
        {
            UsesHeadset = usesHeadset;
            // With a live headset the real pose map must remain unambiguous.
            // Only the standalone F2 simulator needs three virtual devices.
            devices = new InputDevice[usesHeadset ? 0 : 3];
            for (int i = 0; i < devices.Length; i++)
            {
                devices[i] = InputSystem.AddDevice<BoxingPoseDevice>();
                InputSystem.SetDeviceUsage(devices[i], i == 0 ? "Head" : i == 1 ? "LeftHand" : "RightHand");
            }
            Reset();
        }

        public void Dispose()
        {
            foreach (var device in devices)
                if (device.added) InputSystem.RemoveDevice(device);
        }

        public void Reset()
        {
            crouch = cover = 0f;
            controls.Reset();
        }

        public void Cancel() => controls.Cancel();

        private void Send(int i, Vector3 position, Quaternion rotation)
        {
            var state = new BoxingPoseState { position = position, rotation = rotation, tracked = 1 };
            InputState.Change(devices[i], ref state);
        }

        public Vector2 Tick(Keyboard keys, Mouse mouse, ref float yaw, ref float pitch,
            DesktopSlip slip, Transform eye, Transform left, Transform right, bool canSwing = true)
        {
            float dt = Mathf.Min(.08f, Time.unscaledDeltaTime);
            if (keys != null)
            {
                if (keys.rKey.wasPressedThisFrame) { Reset(); pitch = yaw = 0f; }
                yaw = MouseBoxing.Rotate(yaw, keys.leftArrowKey.isPressed, keys.rightArrowKey.isPressed, dt);
            }

            bool guard = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
            // Losing capture is not a release gesture. In particular, Unity
            // can unlock the cursor on Esc before the pause callback.
            if (mouse == null && (keys == null || controls.Left.Held || controls.Right.Held))
                controls.Cancel();
            if (!canSwing)
            {
                if (controls.Left.Held) controls.Left.Cancel();
                if (controls.Right.Held) controls.Right.Cancel();
            }
            Vector2 look = controls.Step(dt, guard,
                canSwing && mouse != null && mouse.leftButton.wasPressedThisFrame,
                canSwing && mouse != null && mouse.rightButton.wasPressedThisFrame,
                mouse != null && mouse.leftButton.isPressed,
                mouse != null && mouse.rightButton.isPressed,
                mouse == null ? Vector2.zero : mouse.delta.ReadValue(),
                canSwing && keys != null && keys.jKey.wasPressedThisFrame, canSwing && keys != null && keys.kKey.wasPressedThisFrame);
            // The real headset owns the view when a live XR session is active.
            if (!UsesHeadset && !(keys != null && keys.rKey.wasPressedThisFrame))
                MouseBoxing.Look(look, ref yaw, ref pitch);
            cover = Mathf.MoveTowards(cover, guard ? 1f : 0f, dt * 7f);
            crouch = Mathf.MoveTowards(crouch, keys != null && keys.cKey.isPressed ? 1f : 0f, dt * 3.5f);
            // Keep the eye, both gloves and the humanoid on one slip pose.
            Vector3 head = slip.SimulatedHead(crouch);
            Quaternion view = Quaternion.Euler(pitch, 0f, slip.Roll);
            if (!UsesHeadset) Send(0, head, view);
            for (int i = 1; i <= 2; i++)
            {
                float side = i == 1 ? -1f : 1f;
                var hand = controls.Hand(i);
                var palm = Vector3.Lerp(hand.Position, new Vector3(side * .168f, -.064f, .32f), cover);
                Quaternion rotation = Quaternion.Slerp(Quaternion.Euler(-25f - cover * 34f, -side * 10f, -side * 10f),
                    Quaternion.identity, hand.Extension);
                if (UsesHeadset)
                    (i == 1 ? left : right).SetPositionAndRotation(eye.position + eye.rotation * palm, eye.rotation * rotation);
                else Send(i, head + view * palm, view * rotation);
            }
            return keys == null ? Vector2.zero : new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                keys.wKey.ReadValue() - keys.sKey.ReadValue());
        }
    }

    // Unpressed mouse movement looks around. Each button owns one glove.
    // Each hand keeps its own aim, reach and strike/retraction phase.
    internal sealed class MouseBoxing
    {
        internal sealed class GloveMotion
        {
            private readonly float side;
            private Vector2 aim, strikeAim, queuedAim;
            private float travel, shotRange, queuedRange;
            private bool returning, pending;
            internal bool Held { get; private set; }
            internal bool Extending { get; private set; }
            internal int Swings { get; private set; }
            internal float Range { get; private set; }
            internal Vector3 Position { get; private set; }
            internal float Extension => Mathf.InverseLerp(.36f, .68f, Position.z);
            internal GloveMotion(float sign) { side = sign; Reset(); }
            private Vector3 Rest => new Vector3(.195f * side, -.19f, .29f);

            internal void Reset()
            {
                Range = .68f;
                Swings = 0;
                Position = Rest;
                Cancel();
            }

            internal void Cancel()
            {
                Held = Extending = returning = pending = false;
                aim = strikeAim = queuedAim = Vector2.zero;
                travel = 0f;
            }

            internal void Begin()
            {
                Held = true;
                aim = Vector2.zero;
            }

            internal void Drag(Vector2 delta)
            {
                if (!Held) return;
                // Both screen axes steer the glove. Preserve the per-hand
                // depth adjustment on Y, even when the vertical aim saturates.
                aim.x = Mathf.Clamp(aim.x + delta.x * .0019f, -.275f, .275f);
                aim.y = Mathf.Clamp(aim.y + delta.y * .0020f, -.295f, .22f);
                Range = Mathf.Clamp(Range + delta.y * .0014f, .53f, .81f);
            }

            internal void Animate(float dt, bool heldNow, bool hotkey)
            {
                Extending = false;
                bool released = Held && !heldNow;
                if (released || (hotkey && !Held))
                {
                    if (!pending)
                    {
                        queuedAim = released ? aim : Vector2.zero;
                        queuedRange = Range;
                        pending = true;
                    }
                    Held = false;
                }
                if (pending && !returning && travel <= 0f)
                {
                    pending = false;
                    strikeAim = queuedAim;
                    shotRange = queuedRange;
                    travel = .16f;
                    Swings++;
                }
                if (travel > 0f)
                {
                    var target = new Vector3(side * .025f + strikeAim.x, -.025f + strikeAim.y, shotRange);
                    Vector3 previous = Position;
                    Position = Vector3.MoveTowards(previous, Vector3.ClampMagnitude(target, .83f), dt * 5.2f);
                    Extending = Position.z > previous.z + .00001f;
                    travel -= dt;
                    if (travel <= 0f) returning = true;
                    return;
                }
                var rest = Rest;
                if (Held)
                {
                    // Work in view-relative coordinates: a vertical drag
                    // must not slide the fist sideways as its depth changes.
                    rest.z = .34f + (Range - .68f) * .45f;
                    rest.x = rest.z * (side * .49f + Mathf.Clamp(aim.x * 1.70f, -.44f, .44f));
                    rest.y = rest.z * (-.155f + aim.y * 1.35f);
                }
                Position = Vector3.MoveTowards(Position, rest, dt * (returning ? 3.65f : 2.3f));
                if (returning && (Position - rest).sqrMagnitude < .00001f) returning = false;
            }
        }

        internal readonly GloveMotion Left = new GloveMotion(-1f), Right = new GloveMotion(1f);
        // 0 = camera, 1 = left, 2 = right. The newest press owns a two-button drag.
        internal int Selected { get; private set; }
        internal bool Guarding { get; private set; }
        internal GloveMotion Hand(int i) => i == 1 ? Left : Right;
        internal static float Rotate(float yaw, bool left, bool right, float delta) =>
            Mathf.Repeat(yaw + ((right ? 1 : 0) - (left ? 1 : 0)) * 100f * delta + 180f, 360f) - 180f;

        internal static void Look(Vector2 motion, ref float yaw, ref float pitch)
        {
            if (motion == Vector2.zero) return;
            const float sensitivity = .14f;
            yaw = Mathf.Repeat(yaw + Mathf.Clamp(motion.x * sensitivity, -30f, 30f) + 180f, 360f) - 180f;
            pitch = Mathf.Clamp(pitch - Mathf.Clamp(motion.y * sensitivity, -24f, 24f), -45f, 50f);
        }

        internal void Reset() { Left.Reset(); Right.Reset(); Guarding = false; Selected = 0; }
        internal void Cancel() { Left.Cancel(); Right.Cancel(); Guarding = false; Selected = 0; }

        // Return only the motion belonging to the camera. In particular the last
        // delta of a drag must affect the punch and never flick the camera.
        internal Vector2 Step(float dt, bool guard, bool downL, bool downR, bool heldL, bool heldR,
            Vector2 delta, bool jabL = false, bool jabR = false)
        {
            bool gesture = Left.Held || Right.Held || downL || downR || heldL || heldR;
            if (guard) { Cancel(); jabL = jabR = downL = downR = false; }
            Guarding = guard;
            if (downL) { Left.Begin(); Selected = 1; }
            if (downR) { Right.Begin(); Selected = 2; }

            // Ignore the press frame: its delta may predate the click.
            if (Selected != 0 && !downL && !downR)
                Hand(Selected).Drag(delta);

            Left.Animate(dt, heldL, jabL);
            Right.Animate(dt, heldR, jabR);
            if (!Left.Held) Selected = Right.Held ? 2 : 0;
            else if (!Right.Held) Selected = 1;
            return gesture ? Vector2.zero : delta;
        }
    }
}
