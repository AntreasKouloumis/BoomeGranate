using UnityEngine;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>
    /// A 3D scene shown as one picture inside a screen. It is measured in the same units as the interface: a point at
    /// depth 0 lies exactly on the interface, and a smaller z is closer to the viewer.
    /// </summary>
    public sealed class Stage3D
    {
        const float Angle = 36;
        static readonly int fire = Shader.PropertyToID("_Fire"), fireColor = Shader.PropertyToID("_FireColor");
        static RenderTexture film;
        static Material solid, soft, layer, cardBack;

        public readonly Transform Root;
        /// <summary>Where the viewer looks from.</summary>
        public readonly Vector3 Eye;
        readonly Camera camera;
        readonly RawImage picture;
        readonly Vector2 center;

        /// <summary>Everything between this stage and the interface below it is see-through. The box is measured in the column.</summary>
        public Stage3D(Transform column, float x, float y, float width, float height)
        {
            center = new Vector2(x + width / 2, y + height / 2);
            Root = new GameObject("Stage3D").transform;

            float away = height / 2 / Mathf.Tan(Angle / 2 * Mathf.Deg2Rad);
            camera = new GameObject("Camera3D", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(Root, false);
            camera.transform.localPosition = Eye = new Vector3(0, 0, -away);
            camera.fieldOfView = Angle;
            camera.nearClipPlane = away * .08f;
            camera.farClipPlane = away * 2;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0, 0, 0, 0);
            camera.allowHDR = false;
            camera.targetTexture = Film(column, width, height);

            var box = Ui.Box(column, "Stage3D", x, y, width, height);
            picture = box.gameObject.AddComponent<RawImage>();
            picture.texture = camera.targetTexture;
            picture.material = Paint(ref layer, "Layer");
            picture.raycastTarget = false;
            Light(Vector3.zero, 0, Color.black);
        }

        /// <summary>One picture is shared by all screens, because only one of them is open at a time.</summary>
        static RenderTexture Film(Transform column, float width, float height)
        {
            // Full sharpness up to a Full HD screen. Finer screens get the same picture enlarged a little.
            float k = Mathf.Min(column.GetComponentInParent<Canvas>().scaleFactor, 1080 / Mathf.Max(width, 1080));
            int w = Mathf.Max(16, Mathf.RoundToInt(width * k)), h = Mathf.Max(16, Mathf.RoundToInt(height * k));
            if (film && film.width == w && film.height == h) return film;
            if (film) { film.Release(); Object.Destroy(film); }
            film = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "Stage3D", antiAliasing = 4 };
            return film;
        }

        static Material Paint(ref Material m, string shader)
        {
            return m ? m : m = new Material(Resources.Load<Shader>("Boomegranate/Shaders/" + shader));
        }

        /// <summary>The place in the scene that lies on this point of the column.</summary>
        public Vector3 At(float x, float y, float z = 0) { return new Vector3(x - center.x, center.y - y, z); }

        /// <summary>An empty holder, to move several pieces together.</summary>
        public Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent ? parent : Root, false);
            return t;
        }

        public Solid Add(Mesh mesh, Transform parent = null, float shine = .5f)
        {
            var s = Make(mesh, parent, Paint(ref solid, "Solid"));
            s.Shine = shine;
            s.Tint(Color.white);
            return s;
        }

        /// <summary>A blank card with the printed picture on its back.</summary>
        public Transform AddCard(Transform parent, float width, float height, float depth, float corner)
        {
            var card = Add(Models.Card(width, height, depth, corner), parent, .06f);
            if (!cardBack) { Paint(ref cardBack, "Solid"); cardBack.mainTexture = Ui.Art("cardBack").texture; }
            var back = Make(Models.CardBack(width, height, depth, corner), card.T, cardBack);
            back.Shine = .06f;
            back.Tint(Color.white);
            return card.T;
        }

        /// <summary>A soft round spot: a shadow in a dark colour, a glow in a bright one.</summary>
        public Solid AddSpot(Color color, Transform parent = null)
        {
            var s = Make(Models.Square, parent, Paint(ref soft, "Soft"));
            s.Tint(color);
            return s;
        }

        Solid Make(Mesh mesh, Transform parent, Material material)
        {
            var g = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent ? parent : Root, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return new Solid(r);
        }

        /// <summary>The light of the spark. Black switches it off.</summary>
        public void Light(Vector3 at, float reach, Color color)
        {
            var p = Root.position + at;
            Shader.SetGlobalVector(fire, new Vector4(p.x, p.y, p.z, reach));
            Shader.SetGlobalVector(fireColor, new Vector4(color.r, color.g, color.b, 0));
        }

        /// <summary>Stops the drawing. The interface around the stage stays as it is.</summary>
        public void Hide()
        {
            if (Root) Root.gameObject.SetActive(false);
            if (picture) picture.enabled = false;
        }

        public void Close()
        {
            Hide();
            if (!Root) return;
            // Unity reports an error when a picture is thrown away while a camera still points at it.
            camera.targetTexture = null;
            Object.Destroy(Root.gameObject);
        }
    }

    /// <summary>One 3D piece with its own colour.</summary>
    public sealed class Solid
    {
        static readonly int tint = Shader.PropertyToID("_Tint"), look = Shader.PropertyToID("_Look");
        public readonly Transform T;
        public float Shine;
        readonly Renderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public Solid(Renderer r) { renderer = r; T = r.transform; }

        /// <summary>Own light goes from 0, shaded like clay, to 1, the plain colour.</summary>
        public void Tint(Color c, float ownLight = 0)
        {
            block.SetVector(tint, new Vector4(c.r, c.g, c.b, c.a));
            block.SetVector(look, new Vector4(Shine, ownLight, 0, 0));
            renderer.SetPropertyBlock(block);
        }

        public void Place(Vector3 at, float size) { T.localPosition = at; T.localScale = Vector3.one * size; }

        public bool Visible { set { renderer.enabled = value; } }
    }
}
