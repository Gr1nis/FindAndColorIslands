using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.AssetImporters;

// Interleaved packed glTF data. The primary mesh remains editable as one asset.
[ScriptedImporter(2, "square")]
public sealed class TownImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        var data=File.ReadAllBytes(ctx.assetPath);
        int nv=System.BitConverter.ToInt32(data,0), ni=System.BitConverter.ToInt32(data,4);
        if(data.Length!=8+40*nv+4*ni) throw new InvalidDataException("Invalid island buffer");
        var mesh=new Mesh {name=ctx.assetPath.EndsWith("Amber.square")?"Янтарный лес":ctx.assetPath.EndsWith("Towers.square")?"Башни заката":ctx.assetPath.EndsWith("Snow.square")?"Снежный перевал":ctx.assetPath.EndsWith("Lavender.square")?"Лавандовые холмы":ctx.assetPath.EndsWith("Harbor.square")?"Маяк в тумане":"Яблочная площадь", indexFormat=IndexFormat.UInt32};
        mesh.SetVertexBufferParams(nv,
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,2));
        // Preserve positions, the exact ID and the ink attributes. Normals use one SNORM byte per axis.
        var compact=new byte[32*nv];
        for(int i=0;i<nv;i++){
            int src=8+40*i,dst=32*i;
            System.Buffer.BlockCopy(data,src,compact,dst,12);
            for(int axis=0;axis<3;axis++){
                float value=System.BitConverter.ToSingle(data,src+12+axis*4);
                compact[dst+12+axis]=unchecked((byte)Mathf.Clamp(Mathf.RoundToInt(value*127),-127,127));
            }
            System.Buffer.BlockCopy(data,src+24,compact,dst+16,16);
        }
        mesh.SetVertexBufferData(compact,0,0,compact.Length);
        mesh.SetIndexBufferParams(ni,IndexFormat.UInt32);
        var indices=new int[ni];
        System.Buffer.BlockCopy(data,8+40*nv,indices,0,4*ni);
        mesh.SetIndexBufferData(indices,0,0,ni);
        mesh.subMeshCount=1;
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,ni));
        mesh.RecalculateBounds();
        ctx.AddObjectToAsset("Town",mesh);
        ctx.SetMainObject(mesh);
    }
}

