using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Cria o material de skybox da condicao animada a partir da imagem
/// equirretangular gerada para o projeto.
///
/// A imagem e importada como cubemap, nao como textura plana, por causa de um
/// artefato concreto. No shader panoramico a coordenada horizontal sai de um
/// atan2, que salta de 1 para 0 na emenda de longitude. A GPU escolhe o nivel de
/// mipmap pela diferenca dessa coordenada entre pixels vizinhos, entao na coluna
/// da emenda ela le um salto de textura inteira e desce para o menor mipmap, o
/// de um texel so. Sai dali uma linha de dois pixels pintada com a cor media da
/// imagem: escura contra o horizonte claro, clara contra o ceu escuro. O mesmo
/// acontece nos polos, onde a longitude varre tudo em poucos pixels, e ali a
/// linha aparece deitada. Amostrar cubemap nao tem esse salto, porque a direcao
/// varia continuamente ao atravessar a borda de uma face.
///
/// O material precisa existir como asset, e nao ser montado em tempo de
/// execucao, por um motivo pratico: um shader que nao e referenciado por nenhum
/// asset nao entra na build, e Shader.Find devolveria nulo no dispositivo.
/// Como o material fica em Resources, ele e o shader vao junto.
/// </summary>
public static class SkyboxMaterialBuilder
{
    private const string TexturePath = "Assets/Resources/CozyPong/Skybox_C2_Lively.png";
    private const string MaterialPath = "Assets/Resources/CozyPong/Skybox_C2_Lively.mat";
    private const string ShaderName = "Skybox/Cubemap";

    // Teto para o tamanho de face. A imagem de origem tem 4096 px para 360
    // graus, entao o Unity costuma escolher 1024 por face, que e o proprio
    // detalhe que a imagem carrega; o teto so impede que ele va alem disso e
    // gaste memoria inventando resolucao.
    private const int MaxFaceSize = 2048;

    [MenuItem("Cozy Pong/Gerar material de skybox", false, 20)]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<Texture>(TexturePath) == null)
        {
            EditorUtility.DisplayDialog("Skybox",
                "Nao encontrei a imagem em:\n" + TexturePath, "Entendi");
            return;
        }

        ConfigureTextureImport();

        Cubemap cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(TexturePath);
        if (cubemap == null)
        {
            EditorUtility.DisplayDialog("Skybox",
                "A imagem nao foi importada como cubemap. Confira o campo Texture " +
                "Shape no Inspector de:\n" + TexturePath, "Entendi");
            return;
        }

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Skybox",
                "O shader '" + ShaderName + "' nao foi encontrado nesta instalacao do Unity.",
                "Entendi");
            return;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null && material.shader != shader)
        {
            // O material antigo guarda propriedades e keywords do shader
            // panoramico que nao existem mais aqui. Recriar sai mais limpo do
            // que remendar, e nada referencia este asset pelo guid: ele e
            // carregado por Resources.Load, pelo caminho.
            AssetDatabase.DeleteAsset(MaterialPath);
            material = null;
        }

        if (material == null)
        {
            material = new Material(shader);
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        material.SetTexture("_Tex", cubemap);
        // O brilho vem das configuracoes para que reconstruir o material nao
        // desfaca o ajuste feito no slider.
        if (material.HasProperty("_Exposure"))
            material.SetFloat("_Exposure", CozyPongSettings.Instance.skyboxBrightness);
        if (material.HasProperty("_Rotation")) material.SetFloat("_Rotation", 0f);

        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Cozy Pong] Skybox da condicao animada pronta em " + MaterialPath +
                  " (cubemap de " + cubemap.width + " px por face). Ela e carregada por " +
                  "Resources.Load, nao precisa ser ligada na cena.");
        Selection.activeObject = material;
    }

    private static void ConfigureTextureImport()
    {
        TextureImporter importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if (importer == null) return;

        // A forma da textura e o modo de conversao ficam no bloco de
        // configuracoes, nao em propriedades soltas do importador.
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureShape = TextureImporterShape.TextureCube;
        settings.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
        settings.cubemapConvolution = TextureImporterCubemapConvolution.None;
        settings.seamlessCubemap = true;
        settings.sRGBTexture = true;
        settings.filterMode = FilterMode.Bilinear;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.mipmapEnabled = true;
        importer.SetTextureSettings(settings);

        importer.maxTextureSize = MaxFaceSize;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;

        // Sem condicional. A imagem e gerada fora do Unity e reimportada quando
        // muda, e um reimport pode devolver campos ao padrao sem aviso; foi o
        // que fez a versao anterior deste metodo parecer que nao tinha efeito,
        // porque ela so reaplicava quando ja notava diferenca.
        importer.SaveAndReimport();
    }
}
