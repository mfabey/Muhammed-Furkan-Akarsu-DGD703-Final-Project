using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>Projeyi sıfırdan kurar: model içe aktarma ayarı, malzemeler, karakter prefabları, ayar dosyaları, sahne.</summary>
    public static class Kurulum
    {
                public const string Sahne = "Assets/Scenes/Game.unity";
        static readonly string[] Modeller = { "IsAdami", "GundelikErkek", "Kapusonlu", "SapkaliAmca", "Tatilci", "SirtCantali", "ElbiseliKadin", "GundelikKadin", "GezginKadin" };
        static StringBuilder gunluk;

        // Renk rolleri: "Malzeme" ya da "Malzeme@MeshParçası". Tabloda olmayan malzeme özgün rengiyle kalır.
        static readonly Dictionary<string, RenkRolu> Ortak = new Dictionary<string, RenkRolu> {
            { "Skin", RenkRolu.Ten }, { "Skin_Darker", RenkRolu.Ten }, { "Hair", RenkRolu.Sac }, { "Hair_Blond", RenkRolu.Sac }, { "Hair_Brown", RenkRolu.Sac }, { "Eyebrows", RenkRolu.Kas } };
        static readonly Dictionary<string, Dictionary<string, RenkRolu>> Ozel = new Dictionary<string, Dictionary<string, RenkRolu>> {
            { "IsAdami", new Dictionary<string, RenkRolu> { { "Suit", RenkRolu.Ust }, { "Tie", RenkRolu.Aksesuar } } },
            { "GundelikErkek", new Dictionary<string, RenkRolu> { { "LightBrown", RenkRolu.Ust }, { "LightBlue", RenkRolu.Alt } } },
            { "Kapusonlu", new Dictionary<string, RenkRolu> { { "Purple", RenkRolu.Ust }, { "Purple@Casual_Feet", RenkRolu.Sabit }, { "LightBlue", RenkRolu.Alt } } },
            { "SapkaliAmca", new Dictionary<string, RenkRolu> { { "Beige@Farmer_Body", RenkRolu.Ust }, { "LightBlue", RenkRolu.Alt }, { "Red", RenkRolu.Aksesuar } } },
            { "Tatilci", new Dictionary<string, RenkRolu> { { "LightBrown", RenkRolu.Ust }, { "Red_Dark", RenkRolu.Alt }, { "Red_Dark@Beach_Feet", RenkRolu.Sabit } } },
            { "SirtCantali", new Dictionary<string, RenkRolu> { { "Green", RenkRolu.Ust }, { "LightGreen", RenkRolu.Ust2 }, { "Brown2", RenkRolu.Alt }, { "Green@Backpack", RenkRolu.Aksesuar }, { "LightGreen@Backpack", RenkRolu.Aksesuar } } },
            { "ElbiseliKadin", new Dictionary<string, RenkRolu> { { "LimeGreen", RenkRolu.Ust }, { "Red@Formad_Head", RenkRolu.Sac }, { "Brown@Formad_Head", RenkRolu.Kas } } },
            { "GundelikKadin", new Dictionary<string, RenkRolu> { { "White@Casual_Body", RenkRolu.Ust }, { "Orange", RenkRolu.Alt }, { "Hair_Blond", RenkRolu.Sac }, { "Hair_Brown", RenkRolu.Kas } } },
            { "GezginKadin", new Dictionary<string, RenkRolu> { { "LightGreen", RenkRolu.Ust }, { "Green", RenkRolu.Ust2 }, { "LightGreen@Adventurer_Legs", RenkRolu.Alt }, { "Hair_Brown", RenkRolu.Sac } } } };

        public static void Calis()
        {
            gunluk = new StringBuilder(); bool ok = false;
            try { Kur(); ok = true; }
            catch (Exception e) { gunluk.AppendLine("HATA: " + e); Debug.LogError(e); }
            File.WriteAllText("/tmp/mk_kurulum.txt", gunluk.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Ses kimliklerini Assets/Audio altındaki dosyalara bağlar; oyun sesleri isimle değil bu listeden alır.</summary>
        static int SesKutuphanesi()
        {
            string[,] es = {
                { "it", "SFX_Push" }, { "it_bos", "SFX_PushMiss" }, { "tekme", "SFX_Kick" }, { "giris", "SFX_Board" }, { "kusursuz", "SFX_Perfect" },
                { "kapi_ac", "SFX_DoorOpen" }, { "kapi_kapan", "SFX_DoorClose" }, { "kapi_uyari", "SFX_DoorWarning" }, { "duduk", "SFX_Whistle" }, { "zil", "SFX_Bell" },
                { "melodi", "SFX_DepartureMelody" }, { "tik", "SFX_Tick" }, { "sikisma", "SFX_Jam" }, { "pop", "SFX_Pop" }, { "para", "SFX_Money" }, { "hata", "SFX_Error" },
                { "tren_gelis", "SFX_TrainArrive" }, { "tren_kalkis", "SFX_TrainDepart" }, { "ortam", "SFX_StationAmbience" } };
            var kut = Varlik("Assets/Resources/AudioLibrary.asset", () => ScriptableObject.CreateInstance<AudioLibrary>());
            int n = es.GetLength(0); kut.ids = new string[n]; kut.clips = new AudioClip[n];
            for (int i = 0; i < n; i++)
            {
                kut.ids[i] = es[i, 0]; kut.clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + es[i, 1] + ".wav");
                if (kut.clips[i] == null) throw new Exception("ses dosyasi yok: " + es[i, 1]);
            }
            EditorUtility.SetDirty(kut); AssetDatabase.SaveAssets(); return n;
        }

        static void Klasor(string yol) { if (!AssetDatabase.IsValidFolder(yol)) { Klasor(Path.GetDirectoryName(yol)); AssetDatabase.CreateFolder(Path.GetDirectoryName(yol), Path.GetFileName(yol)); } }

        static T Varlik<T>(string yol, Func<T> yarat) where T : UnityEngine.Object
        {
            var v = AssetDatabase.LoadAssetAtPath<T>(yol); if (v != null) return v;
            v = yarat(); AssetDatabase.CreateAsset(v, yol); return v;
        }

        static void Kur()
        {
            foreach (var k in new[] { "Assets/Art/Materials", "Assets/Art/Animations", "Assets/Art/UI", "Assets/Prefabs/Characters", "Assets/Prefabs/UI", "Assets/Resources", "Assets/Scenes", "Assets/Fonts", "Assets/Audio" }) Klasor(k);

            // 1) modeller: eski tip (Legacy) animasyonla içe aktar; hızını kendimiz yönetiyoruz
            foreach (var ad in Modeller)
            {
                string yol = "Assets/Art/Characters/" + ad + ".glb"; var imp = AssetImporter.GetAtPath(yol);
                if (imp == null) throw new Exception("model yok: " + yol);
                var so = new SerializedObject(imp); var p = so.FindProperty("importSettings.animationMethod");
                if (p != null && p.enumValueIndex != 1) { p.enumValueIndex = 1; so.ApplyModifiedPropertiesWithoutUndo(); imp.SaveAndReimport(); gunluk.AppendLine("yeniden ice aktarildi: " + ad); }
            }

            // 2) temel malzemeler
            Shader lit = Shader.Find("Universal Render Pipeline/Lit"), unlit = Shader.Find("Universal Render Pipeline/Unlit"), yazi = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/WorldText.shader");
            if (lit == null || unlit == null || yazi == null) throw new Exception("shader bulunamadi lit=" + lit + " unlit=" + unlit + " yazi=" + yazi);
            var temel = Varlik("Assets/Art/Materials/Temel.mat", () => new Material(lit)); temel.shader = lit; temel.SetFloat("_Smoothness", 0.15f); temel.SetFloat("_Metallic", 0f); temel.enableInstancing = true;
            var cam = Varlik("Assets/Art/Materials/Cam.mat", () => new Material(lit)); cam.shader = lit;
            cam.SetFloat("_Surface", 1f); cam.SetFloat("_Blend", 0f); cam.SetFloat("_SrcBlend", 5f); cam.SetFloat("_DstBlend", 10f); cam.SetFloat("_SrcBlendAlpha", 1f); cam.SetFloat("_DstBlendAlpha", 10f); cam.SetFloat("_ZWrite", 0f);
            cam.SetFloat("_Smoothness", 0.9f); cam.SetColor("_BaseColor", new Color(0.6f, 0.75f, 0.85f, 0.25f));
            cam.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); cam.SetOverrideTag("RenderType", "Transparent"); cam.renderQueue = 3000; cam.SetShaderPassEnabled("ShadowCaster", false); cam.SetShaderPassEnabled("DepthOnly", false);
            var isiksiz = Varlik("Assets/Art/Materials/Isiksiz.mat", () => new Material(unlit)); isiksiz.shader = unlit;
            var yaziMat = Varlik("Assets/Art/Materials/Yazi.mat", () => new Material(yazi)); yaziMat.shader = yazi;
            foreach (var m in new[] { temel, cam, isiksiz, yaziMat }) EditorUtility.SetDirty(m);

            // 3) karakter prefabları ve ölçüler
            var modeller = new List<KarakterModeli>();
            foreach (var ad in Modeller) modeller.Add(KarakterKur(ad, temel));

            // 4) ayar dosyaları
            var kat = Varlik("Assets/Resources/KarakterKatalogu.asset", () => ScriptableObject.CreateInstance<KarakterKatalogu>());
            kat.modeller = modeller.ToArray(); kat.temelMat = temel; kat.camMat = cam; kat.isiksizMat = isiksiz; kat.yaziMat = yaziMat; kat.VarsayilanTipler(); EditorUtility.SetDirty(kat);
            foreach (var t in kat.tipler) foreach (var m in t.modeller) if (kat.Model(m) == null) throw new Exception("tip " + t.ad + " bilinmeyen model: " + m);
            var denge = Varlik("Assets/Resources/Denge.asset", () => ScriptableObject.CreateInstance<DengeAyarlari>()); EditorUtility.SetDirty(denge);

            // 5) sahne
            var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameManager").AddComponent<Oyun>();
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f); RenderSettings.fogStartDistance = 34f; RenderSettings.fogEndDistance = 120f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.skybox = null;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.62f, 0.66f); RenderSettings.ambientEquatorColor = new Color(0.50f, 0.50f, 0.53f); RenderSettings.ambientGroundColor = new Color(0.34f, 0.32f, 0.31f);
            EditorSceneManager.SaveScene(sahne, Sahne);
            MenuSceneBuilder.BuildAll();

            // 6) proje ayarları
            PlayerSettings.companyName = "Metro Kapisi Ekibi"; PlayerSettings.productName = "Metro Kapisi";
            PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.colorSpace = ColorSpace.Linear;
            foreach (var g in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
            {
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(g)); if (urp == null) continue;
                urp.shadowDistance = 30f; urp.msaaSampleCount = 4; EditorUtility.SetDirty(urp);
            }
            // ekran sonrası efekt kullanılmıyor; boşuna shader aramasın
            foreach (var g in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
            {
                var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(g)); if (rd == null) continue;
                rd.postProcessData = null; EditorUtility.SetDirty(rd);
            }
            if (Resources.Load<DengeAyarlari>("Denge") == null || Resources.Load<KarakterKatalogu>("KarakterKatalogu") == null) throw new Exception("ayar dosyalari yuklenemiyor");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            gunluk.AppendLine("KURULUM_TAMAM modeller=" + modeller.Count + " sesler=" + SesKutuphanesi());
        }

        static Color OzgunRenk(Material m)
        {
            foreach (var ad in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (m != null && m.HasProperty(ad)) return m.GetColor(ad);
            return Color.gray;
        }

        static AnimationClip KlipBul(UnityEngine.Object[] hepsi, string son)
        {
            foreach (var o in hepsi) if (o is AnimationClip c && c.name.EndsWith("|" + son)) return c;
            foreach (var o in hepsi) if (o is AnimationClip c && c.name == son) return c;
            return null;
        }

        static Transform Bul(Transform kok, string ad) { foreach (var t in kok.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }

        static KarakterModeli KarakterKur(string ad, Material temel)
        {
            string yol = "Assets/Art/Characters/" + ad + ".glb";
            var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(yol); var hepsi = AssetDatabase.LoadAllAssetsAtPath(yol);
            var go = UnityEngine.Object.Instantiate(kaynak); go.name = ad; go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
            foreach (var a in go.GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(a);
            AnimationClip bos = KlipBul(hepsi, "Idle"), yuru = KlipBul(hepsi, "Walk"), kos = KlipBul(hepsi, "Run");
            if (bos == null || yuru == null || kos == null) throw new Exception(ad + ": klip eksik Idle=" + bos + " Walk=" + yuru + " Run=" + kos);
            if (!bos.legacy || !yuru.legacy || !kos.legacy) throw new Exception(ad + ": klipler Legacy degil");
            // Dinlenme duruşu (glTF düğüm değerleri). Kaynak klipler yalnızca oynayan kemikleri içerir;
            // eksik kemikler dinlenme değeriyle doldurulur, yoksa klip değişince ayaklar son pozda kalır.
            var dinlenme = new List<(Transform t, Vector3 p, Quaternion r, Vector3 s)>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t != go.transform) dinlenme.Add((t, t.localPosition, t.localRotation, t.localScale));
            bos = KlipHazirla(ad, "Bos", bos, go, dinlenme); yuru = KlipHazirla(ad, "Yuru", yuru, go, dinlenme); kos = KlipHazirla(ad, "Kos", kos, go, dinlenme);
            var anim = go.AddComponent<Animation>(); anim.playAutomatically = false;
            // AddClip'e klibin kendi adı verilir: farklı ad verilirse Unity kaydedilmeyen bir kopya üretir
            anim.AddClip(bos, bos.name); anim.AddClip(yuru, yuru.name); anim.AddClip(kos, kos.name); anim.clip = bos;

            var km = new KarakterModeli { ad = ad, klipBos = bos.name, klipYuru = yuru.name, klipKos = kos.name };
            var yuvalar = new List<MalzemeYuvasi>(); var cizerler = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            float enAlt = 1e9f, enUst = -1e9f; var sbM = new StringBuilder();
            for (int ci = 0; ci < cizerler.Length; ci++)
            {
                var c = cizerler[ci]; var ozgun = c.sharedMaterials; var yeni = new Material[ozgun.Length];
                for (int yi = 0; yi < ozgun.Length; yi++)
                {
                    string mad = ozgun[yi] != null ? ozgun[yi].name : "?"; RenkRolu rol = RenkRolu.Sabit;
                    var oz = Ozel.TryGetValue(ad, out var t) ? t : null;
                    if (oz != null && oz.TryGetValue(mad + "@" + c.name, out var r1)) rol = r1; else if (oz != null && oz.TryGetValue(mad, out var r2)) rol = r2; else if (Ortak.TryGetValue(mad, out var r3)) rol = r3;
                    yuvalar.Add(new MalzemeYuvasi { renderer = ci, yuva = yi, ad = mad, rol = rol, renk = OzgunRenk(ozgun[yi]) });
                    yeni[yi] = temel; sbM.Append(c.name + "/" + mad + ":" + rol + " ");
                }
                c.sharedMaterials = yeni; c.updateWhenOffscreen = false;
                var b = c.sharedMesh.bounds; var m = c.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++) { var kose = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)); float y = m.MultiplyPoint3x4(kose).y; enAlt = Mathf.Min(enAlt, y); enUst = Mathf.Max(enUst, y); }
            }
            km.yuvalar = yuvalar.ToArray(); km.boy = enUst - enAlt;

            // doğal yürüyüş ve koşu hızı: yerdeki ayağın gövdeye göre geriye kayma hızı
            Transform aL = Bul(go.transform, "Foot.L"), aR = Bul(go.transform, "Foot.R"), kafaUcu = Bul(go.transform, "Head_end"), kafa = Bul(go.transform, "Head");
            float yon; km.yuruyusHizi = HizOlc(go, yuru, aL, aR, out yon, out float yanY); float yonK; km.kosuHizi = HizOlc(go, kos, aL, aR, out yonK, out float yanK);
            km.modelYaw = yon > 0 ? 180f : 0f;   // yerdeki ayak geriye gider: +z'ye kayıyorsa model -z'ye bakıyordur
            foreach (var d in dinlenme) { d.t.localPosition = d.p; d.t.localRotation = d.r; d.t.localScale = d.s; }
            bos.SampleAnimation(go, 0f);
            if (kafa != null) { km.kafaMerkez = kafa.position; km.kafaYaricap = kafaUcu != null ? Mathf.Max(0.08f, (kafaUcu.position - kafa.position).magnitude * 0.6f) : 0.12f; }
            gunluk.AppendLine(ad + " boy=" + km.boy.ToString("0.000") + " kafaUcuY=" + (kafaUcu != null ? kafaUcu.position.y.ToString("0.000") : "yok") + " yuru=" + km.yuruyusHizi.ToString("0.00") + "(yon " + yon.ToString("0.00") + " yan " + yanY.ToString("0.00") + " sure " + yuru.length.ToString("0.00") + ") kos=" + km.kosuHizi.ToString("0.00") + "(yon " + yonK.ToString("0.00") + " sure " + kos.length.ToString("0.00") + ") modelYaw=" + km.modelYaw + " cizer=" + cizerler.Length);
            gunluk.AppendLine("   " + sbM);

            string pyol = "Assets/Prefabs/Characters/" + ad + ".prefab";
            km.prefab = PrefabUtility.SaveAsPrefabAsset(go, pyol); UnityEngine.Object.DestroyImmediate(go);
            return km;
        }

        /// <summary>Kaynak klibin kopyasını proje dosyası olarak yazar; klipte olmayan kemiklere dinlenme değeri ekler.</summary>
        static AnimationClip KlipHazirla(string model, string ad, AnimationClip kaynak, GameObject go, List<(Transform t, Vector3 p, Quaternion r, Vector3 s)> dinlenme)
        {
            var k = UnityEngine.Object.Instantiate(kaynak); k.legacy = true; k.wrapMode = WrapMode.Loop;
            var konum = new HashSet<string>(); var donus = new HashSet<string>();
            foreach (var b in AnimationUtility.GetCurveBindings(k)) { if (b.propertyName.StartsWith("m_LocalPosition")) konum.Add(b.path); else if (b.propertyName.StartsWith("m_LocalRotation")) donus.Add(b.path); }
            float sure = Mathf.Max(0.05f, k.length); int eklenen = 0;
            foreach (var d in dinlenme)
            {
                if (d.t.GetComponent<Renderer>() != null) continue;
                string yol = AnimationUtility.CalculateTransformPath(d.t, go.transform);
                if (!konum.Contains(yol)) { eklenen++; for (int i = 0; i < 3; i++) k.SetCurve(yol, typeof(Transform), "localPosition." + "xyz"[i], AnimationCurve.Constant(0, sure, d.p[i])); }
                if (!donus.Contains(yol)) { eklenen++; for (int i = 0; i < 4; i++) k.SetCurve(yol, typeof(Transform), "localRotation." + "xyzw"[i], AnimationCurve.Constant(0, sure, d.r[i])); }
            }
            k.EnsureQuaternionContinuity();
            string klasor = "Assets/Art/Animations";
            string yolA = klasor + "/" + model + "_" + ad + ".anim"; AssetDatabase.DeleteAsset(yolA); AssetDatabase.CreateAsset(k, yolA);
            gunluk.AppendLine("   klip " + k.name + " sure=" + k.length.ToString("0.00") + " doldurulan=" + eklenen);
            return k;
        }

        /// <summary>Klibi örnekler; yere en yakın ayağın yatay hızının ortancasını döndürür (m/sn, ölçek 1).</summary>
        static float HizOlc(GameObject go, AnimationClip klip, Transform aL, Transform aR, out float yon, out float yan)
        {
            yon = 0; yan = 0; if (aL == null || aR == null) return 1.5f;
            const int N = 48; float sure = klip.length, adim = sure / N;
            var L = new Vector3[N + 1]; var R = new Vector3[N + 1]; float enAlt = 1e9f, enUst = -1e9f;
            for (int i = 0; i <= N; i++) { klip.SampleAnimation(go, Mathf.Min(sure - 0.0001f, i * adim)); L[i] = aL.position; R[i] = aR.position; enAlt = Mathf.Min(enAlt, Mathf.Min(L[i].y, R[i].y)); enUst = Mathf.Max(enUst, Mathf.Max(L[i].y, R[i].y)); }
            float esik = enAlt + Mathf.Max(0.012f, (enUst - enAlt) * 0.18f);
            var hizlar = new List<float>(); float zTop = 0, xTop = 0;
            for (int i = 0; i < N; i++)
            {
                foreach (var d in new[] { L, R })
                {
                    if (d[i].y > esik || d[i + 1].y > esik) continue;
                    float vz = (d[i + 1].z - d[i].z) / adim, vx = (d[i + 1].x - d[i].x) / adim;
                    hizlar.Add(Mathf.Sqrt(vz * vz + vx * vx)); zTop += vz; xTop += vx;
                }
            }
            if (hizlar.Count == 0) return 1.5f;
            hizlar.Sort(); yon = zTop / hizlar.Count; yan = xTop / hizlar.Count;
            return Mathf.Max(0.3f, hizlar[hizlar.Count / 2]);
        }
    }

    public static class Derleme
    {
        public static void MacDerle()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MenuSceneBuilder.SplashPath, MenuSceneBuilder.MenuPath, Kurulum.Sahne }, locationPathName = "Builds/MetroKapisi.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.None });
            bool ok = r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            File.WriteAllText("/tmp/mk_derleme.txt", "sonuc=" + r.summary.result + " hata=" + r.summary.totalErrors + " boyut_mb=" + (r.summary.totalSize / 1048576f).ToString("0.0") + " sure_sn=" + r.summary.totalTime.TotalSeconds.ToString("0"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
