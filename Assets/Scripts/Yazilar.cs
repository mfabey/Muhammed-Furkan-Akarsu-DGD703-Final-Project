using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Dünyadaki ve arayüzdeki yazılar için işletim sistemi yazı tipi (Japonca ve Türkçe harfler birlikte).</summary>
    public static class Yazilar
    {
        public static Font font; static Material mat;
        public static void Hazirla(KarakterKatalogu kat)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Helvetica Neue", "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Arial Unicode MS", "Arial" }, 48);
            mat = new Material(kat.yaziMat); mat.mainTexture = font.material.mainTexture;
        }
        public static TextMesh Dunya(Transform ebeveyn, string s, Vector3 konum, Quaternion rot, float boy, Color renk, TextAnchor capa = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Yazi"); go.transform.SetParent(ebeveyn, false); go.transform.localPosition = konum; go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>(); tm.font = font; tm.fontSize = 64; tm.characterSize = boy * 10f / 64f; tm.anchor = capa; tm.alignment = TextAlignment.Center; tm.color = renk; tm.text = s;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return tm;
        }
    }
}
