using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(500)]
public class HoverOutline : MonoBehaviour
{
    [Header("Вид обводки")]
    public Color outlineColor = new Color(1f, 0.85f, 0.15f, 1f);
    public float thickness = 0.05f;
    public float cornerRadius = 0.08f;

    [Header("Точность")]
    public bool tightToOpaquePixels = true;
    [Range(0.01f, 0.9f)] public float alphaThreshold = 0.05f;

    [Header("Рендер")]
    public int sortingOrderOffset = 0;

    [Header("Отладка")]
    public bool debugLogs = false;
    [SerializeField] private string _mode = "—";

    private SpriteRenderer _target;
    private SpriteRenderer _outlineSR;
    private Transform _outlineT;
    private Texture2D _tex;
    private Sprite _builtSprite;
    private Vector3 _builtScale;
    private bool _visible;

    private bool _hovered;
    private bool _selected;
    private Color _selectedColor = Color.cyan;

    Color CurrentColor => _selected ? _selectedColor : outlineColor;

    void Awake() { _target = ResolveTarget(); }
    void OnEnable() { RefreshInternal(); }
    void OnDisable() { _hovered = false; Hide(); }

    void OnMouseEnter() { _hovered = true; RefreshInternal(); }
    void OnMouseExit() { _hovered = false; RefreshInternal(); }

    void LateUpdate()
    {
        if (!_visible) return;
        if (_target == null) { Hide(); return; }

        SyncTransform();
        _outlineSR.sortingLayerID = _target.sortingLayerID;
        _outlineSR.sortingOrder = _target.sortingOrder + sortingOrderOffset;
        _outlineSR.color = CurrentColor;
    }

    void OnDestroy()
    {
        if (_outlineSR != null && _outlineSR.sprite != null) Destroy(_outlineSR.sprite);
        if (_tex != null) Destroy(_tex);
        if (_outlineT != null) Destroy(_outlineT.gameObject);
    }

    public void Show()
    {
        _target = ResolveTarget();
        if (_target == null || _target.sprite == null) return;

        if (_outlineT == null) CreateOutlineObject();
        EnsureBuilt();
        if (_outlineSR.sprite == null) return;

        if (_target.sharedMaterial != null)
            _outlineSR.sharedMaterial = _target.sharedMaterial;

        _outlineSR.color = CurrentColor;
        _outlineSR.sortingLayerID = _target.sortingLayerID;
        _outlineSR.sortingOrder = _target.sortingOrder + sortingOrderOffset;

        SyncTransform();
        _outlineT.gameObject.SetActive(true);
        _visible = true;
    }

    public void Hide()
    {
        _visible = false;
        if (_outlineT != null) _outlineT.gameObject.SetActive(false);
    }

    public void SetSelected(Color color)
    {
        _selected = true;
        _selectedColor = color;
        RefreshInternal();
    }

    public void ClearSelected()
    {
        _selected = false;
        RefreshInternal();
    }

    void RefreshInternal()
    {
        if (_selected || _hovered) Show();
        else Hide();
    }

    [ContextMenu("Пересобрать обводку")]
    void ForceRebuild() { _builtSprite = null; _builtScale = Vector3.zero; _mode = "—"; }

    [ContextMenu("Диагностика спрайта")]
    void Diagnose()
    {
        _target = ResolveTarget();
        if (_target == null || _target.sprite == null) { Debug.LogError("Нет sprite"); return; }
        Sprite sp = _target.sprite;
        Texture2D tx = sp.texture;
        Debug.Log(
            $"[HoverOutline '{name}'] sprite='{sp.name}' " +
            $"texture={(tx ? tx.name : "null")} readable={(tx ? tx.isReadable : false)} " +
            $"format={(tx ? tx.format.ToString() : "-")} packed={sp.packed} " +
            $"rect={sp.rect} pivot={sp.pivot} ppu={sp.pixelsPerUnit}", this);
    }

    SpriteRenderer ResolveTarget()
    {
        if (_target != null && _target.enabled) return _target;

        var drag = GetComponent<DraggableObject>();
        if (drag != null && drag.Visual != null)
        {
            var vSR = drag.Visual.GetComponent<SpriteRenderer>();
            if (vSR != null) return vSR;
        }
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.transform != transform && sr.enabled) return sr;

        var own = GetComponent<SpriteRenderer>();
        if (own != null && own.enabled) return own;

        return _target;
    }

    void CreateOutlineObject()
    {
        var go = new GameObject("~Outline_" + name);
        _outlineT = go.transform;
        _outlineSR = go.AddComponent<SpriteRenderer>();
        go.SetActive(false);
    }

    void EnsureBuilt()
    {
        Sprite sp = _target.sprite;
        if (sp == null) return;
        Vector3 ls = _target.transform.lossyScale;
        if (_outlineSR.sprite == null || _builtSprite != sp ||
            (ls - _builtScale).sqrMagnitude > 0.0001f)
            Build(sp);
    }

    void Build(Sprite sp)
    {
        _builtSprite = sp;
        _builtScale = _target.transform.lossyScale;

        Texture2D src = sp.texture;
        bool hasAlpha = src != null &&
                        src.format != TextureFormat.RGB24 &&
                        src.format != TextureFormat.RGB565;

        if (debugLogs)
            Debug.Log(
                $"[HoverOutline '{name}'] Build: sprite='{sp.name}' " +
                $"texture={(src ? src.name : "null")} readable={(src ? src.isReadable : false)} " +
                $"format={(src ? src.format.ToString() : "-")} packed={sp.packed}", this);

        if (tightToOpaquePixels && src != null && src.isReadable && hasAlpha)
        {
            BuildSilhouette(sp, src);
            _mode = "Silhouette";
            return;
        }

        string reason =
            !tightToOpaquePixels ? "tightToOpaquePixels off" :
            src == null ? "texture null" :
            !src.isReadable ? $"'{src.name}' not Read/Write" :
            !hasAlpha ? $"no alpha (format={src.format})" :
            sp.packed ? $"packed atlas '{src.name}'" :
                                   "unknown";
        _mode = "Rectangle fallback: " + reason;
        if (debugLogs) Debug.LogWarning($"[HoverOutline '{name}'] Fallback: {reason}.", this);
        BuildRoundedRect(sp);
    }

    void BuildSilhouette(Sprite sp, Texture2D src)
    {
        float ppu = sp.pixelsPerUnit;
        Vector3 ls = _target.transform.lossyScale;
        float scaleAvg = Mathf.Max(0.0001f, (Mathf.Abs(ls.x) + Mathf.Abs(ls.y)) * 0.5f);

        Rect r = sp.rect;
        int rx = Mathf.RoundToInt(r.x);
        int ry = Mathf.RoundToInt(r.y);
        int rw = Mathf.Min(Mathf.RoundToInt(r.width), src.width - rx);
        int rh = Mathf.Min(Mathf.RoundToInt(r.height), src.height - ry);
        if (rw <= 0 || rh <= 0) { BuildRoundedRect(sp); return; }

        int thicknessPx = Mathf.Max(1, Mathf.RoundToInt(thickness * ppu / scaleAvg));
        int pad = thicknessPx + 2;
        int pw = rw + pad * 2;
        int ph = rh + pad * 2;
        const int MAX_DIM = 2048;
        if (pw > MAX_DIM || ph > MAX_DIM) { BuildRoundedRect(sp); return; }

        Color[] srcPixels = src.GetPixels(rx, ry, rw, rh);

        const float large = 1e9f;
        const float sqrt2 = 1.41421356f;
        float[] dist = new float[pw * ph];

        for (int y = 0; y < ph; y++)
        {
            int sy = y - pad;
            int row = y * pw;
            for (int x = 0; x < pw; x++)
            {
                int sx = x - pad;
                bool op = sx >= 0 && sx < rw && sy >= 0 && sy < rh &&
                          srcPixels[sy * rw + sx].a > alphaThreshold;
                dist[row + x] = op ? 0f : large;
            }
        }
        for (int y = 0; y < ph; y++)
        {
            int row = y * pw;
            for (int x = 0; x < pw; x++)
            {
                int i = row + x;
                if (dist[i] == 0f) continue;
                float d = dist[i];
                if (x > 0) d = Mathf.Min(d, dist[i - 1] + 1f);
                if (y > 0)
                {
                    d = Mathf.Min(d, dist[i - pw] + 1f);
                    if (x > 0) d = Mathf.Min(d, dist[i - pw - 1] + sqrt2);
                    if (x < pw - 1) d = Mathf.Min(d, dist[i - pw + 1] + sqrt2);
                }
                dist[i] = d;
            }
        }
        for (int y = ph - 1; y >= 0; y--)
        {
            int row = y * pw;
            for (int x = pw - 1; x >= 0; x--)
            {
                int i = row + x;
                if (dist[i] == 0f) continue;
                float d = dist[i];
                if (x < pw - 1) d = Mathf.Min(d, dist[i + 1] + 1f);
                if (y < ph - 1)
                {
                    d = Mathf.Min(d, dist[i + pw] + 1f);
                    if (x < pw - 1) d = Mathf.Min(d, dist[i + pw + 1] + sqrt2);
                    if (x > 0) d = Mathf.Min(d, dist[i + pw - 1] + sqrt2);
                }
                dist[i] = d;
            }
        }

        float aa = 0.75f;
        Color32[] pix = new Color32[pw * ph];
        Color32 clear = new Color32(255, 255, 255, 0);
        for (int y = 0; y < ph; y++)
        {
            int sy = y - pad;
            int row = y * pw;
            for (int x = 0; x < pw; x++)
            {
                int sx = x - pad;
                float srcA = (sx >= 0 && sx < rw && sy >= 0 && sy < rh)
                    ? srcPixels[sy * rw + sx].a : 0f;
                float d = dist[row + x];
                float ring = 1f - SmoothStep01(thicknessPx - aa, thicknessPx + aa, d);
                float a = (1f - srcA) * ring;
                pix[row + x] = a <= 0.002f
                    ? clear
                    : new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f, 0f, 255f));
            }
        }
        ApplyTextureAndSprite(pix, pw, ph, ppu, sp.pivot + new Vector2(pad, pad));
    }

    void BuildRoundedRect(Sprite sp)
    {
        float ppu = sp.pixelsPerUnit;
        Bounds b = sp.bounds;
        float w = Mathf.Max(0.001f, b.size.x);
        float h = Mathf.Max(0.001f, b.size.y);
        float t = Mathf.Max(0.001f, thickness);

        float totalW = w + t * 2f, totalH = h + t * 2f;
        int pw = Mathf.Clamp(Mathf.RoundToInt(totalW * ppu), 8, 2048);
        int ph = Mathf.Clamp(Mathf.RoundToInt(totalH * ppu), 8, 2048);

        float pxW = totalW / pw, pxH = totalH / ph;
        float aa = Mathf.Max(0.0005f, 0.5f * (pxW + pxH));
        float hx = w * 0.5f, hy = h * 0.5f;
        float rr = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(hx, hy) * 0.999f);

        Color32[] pix = new Color32[pw * ph];
        Color32 clear = new Color32(255, 255, 255, 0);
        for (int y = 0; y < ph; y++)
        {
            float py = ((y + 0.5f) / ph - 0.5f) * totalH;
            int row = y * pw;
            for (int x = 0; x < pw; x++)
            {
                float pxx = ((x + 0.5f) / pw - 0.5f) * totalW;
                float qx = Mathf.Abs(pxx) - (hx - rr);
                float qy = Mathf.Abs(py) - (hy - rr);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rr;
                float aOut = 1f - SmoothStep01(t - aa, t + aa, d);
                float aIn = SmoothStep01(-aa, aa, d);
                float a = aOut * aIn;
                pix[row + x] = a <= 0.002f
                    ? clear
                    : new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f, 0f, 255f));
            }
        }
        ApplyTextureAndSprite(pix, pw, ph, ppu, sp.pivot + new Vector2(t * ppu, t * ppu));
    }

    void ApplyTextureAndSprite(Color32[] pix, int pw, int ph, float ppu, Vector2 pivotPx)
    {
        if (_outlineSR.sprite != null) Destroy(_outlineSR.sprite);
        if (_tex != null) Destroy(_tex);

        _tex = new Texture2D(pw, ph, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        _tex.SetPixels32(pix);
        _tex.Apply(false, false);

        Vector2 pivotNorm = new Vector2(
            Mathf.Clamp01(pivotPx.x / pw),
            Mathf.Clamp01(pivotPx.y / ph));
        _outlineSR.sprite = Sprite.Create(_tex, new Rect(0, 0, pw, ph), pivotNorm, ppu);
    }

    static float SmoothStep01(float edge0, float edge1, float x)
    {
        if (Mathf.Approximately(edge0, edge1)) return x < edge0 ? 0f : 1f;
        float u = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return u * u * (3f - 2f * u);
    }

    void SyncTransform()
    {
        if (_outlineT == null || _target == null) return;
        _outlineT.SetPositionAndRotation(_target.transform.position, _target.transform.rotation);
        _outlineT.localScale = _target.transform.lossyScale;
    }
}