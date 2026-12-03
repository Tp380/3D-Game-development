using UnityEngine;

public class WaterFlow : MonoBehaviour
{
    public Vector2 scrollSpeed = new Vector2(0f, -2.0f);
    public float rippleScale = 20f;

    private Renderer rend;
    private Vector2 currentOffset;

    void Start()
    {
        rend = GetComponent<Renderer>();
        if (rend != null)
            rend.material.SetTexture("_BaseMap", GenerateWaterTexture(256, 256));
    }

    void Update()
    {
        if (rend == null) return;
        currentOffset += scrollSpeed * Time.deltaTime;
        rend.material.SetTextureOffset("_BaseMap", currentOffset);
    }

    private Texture2D GenerateWaterTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width;
                float v = (float)y / height;
                float n1 = Mathf.PerlinNoise(u * rippleScale, v * rippleScale * 0.08f);
                float n2 = Mathf.PerlinNoise((u + 0.37f) * rippleScale * 1.5f, (v + 0.73f) * rippleScale * 0.12f);
                float brightness = Mathf.Lerp(0.88f, 1.08f, (n1 + n2) * 0.5f);

                tex.SetPixel(x, y, new Color(brightness, brightness, 1f, 1f));
            }
        }

        tex.Apply();
        return tex;
    }
}