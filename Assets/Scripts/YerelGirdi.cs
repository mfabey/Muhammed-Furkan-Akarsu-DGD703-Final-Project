using UnityEngine;
using UnityEngine.InputSystem;

namespace MetroKapisi
{
    /// <summary>Yerel klavye, fare ve oyun kolu. Yalnızca komut üretir; oyuna doğrudan dokunmaz.</summary>
    public class YerelGirdi : IKomutKaynagi
    {
        public float yaw = Mathf.PI, pitch; public bool etkin = true, bakisEtkin = true;
        public int sonBasisKare = -1; public float sonBasisZaman; public Tus sonBasilan;
        readonly DengeAyarlari A;
        public YerelGirdi(DengeAyarlari a) { A = a; }

        public OyuncuKomutu Uret(OyuncuDurumu durum)
        {
            var k = new OyuncuKomutu { kare = Time.frameCount };
            var kb = Keyboard.current; var fare = Mouse.current; var kol = Gamepad.current;
            if (etkin)
            {
                if (bakisEtkin && fare != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 d = fare.delta.ReadValue();
                    float hiz = A.fareHassasiyet * GameSettings.MouseSensitivity;
                    yaw += d.x * hiz; pitch += d.y * hiz;
                }
                if (kb != null)
                {
                    float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                    float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                    k.hareket = new Vector2(x, y);
                    if (kb.spaceKey.wasPressedThisFrame) k.basilan |= Tus.It;
                    if (kb.cKey.wasPressedThisFrame) k.basilan |= Tus.Tekme;
                    if (kb.fKey.wasPressedThisFrame) k.basilan |= Tus.Duduk;
                    if (kb.eKey.wasPressedThisFrame) k.basilan |= Tus.Etkilesim;
                    if (kb.qKey.wasPressedThisFrame) k.basilan |= Tus.Kalkis;
                    if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) k.tutulan |= Tus.Kosu;
                }
                if (fare != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    if (fare.leftButton.wasPressedThisFrame) k.basilan |= Tus.It;
                    if (fare.rightButton.wasPressedThisFrame) k.basilan |= Tus.Tekme;
                }
                if (kol != null)
                {
                    Vector2 sol = kol.leftStick.ReadValue(), sag = kol.rightStick.ReadValue();
                    if (sol.sqrMagnitude > 0.04f) k.hareket = sol;
                    yaw += sag.x * 2.6f * Time.unscaledDeltaTime; pitch += sag.y * 1.8f * Time.unscaledDeltaTime;
                    if (kol.rightTrigger.wasPressedThisFrame || kol.buttonSouth.wasPressedThisFrame) k.basilan |= Tus.It;
                    if (kol.buttonEast.wasPressedThisFrame) k.basilan |= Tus.Tekme;
                    if (kol.buttonNorth.wasPressedThisFrame) k.basilan |= Tus.Duduk;
                    if (kol.buttonWest.wasPressedThisFrame) k.basilan |= Tus.Etkilesim;
                    if (kol.rightShoulder.wasPressedThisFrame) k.basilan |= Tus.Kalkis;
                    if (kol.leftStickButton.isPressed || kol.leftTrigger.isPressed) k.tutulan |= Tus.Kosu;
                }
            }
            pitch = Mathf.Clamp(pitch, A.bakisSinir.x, A.bakisSinir.y);
            k.yaw = yaw; k.pitch = pitch;
            if (k.basilan != Tus.Yok) { sonBasisKare = k.kare; sonBasisZaman = Time.realtimeSinceStartup; sonBasilan = k.basilan; }
            return k;
        }
    }
}
