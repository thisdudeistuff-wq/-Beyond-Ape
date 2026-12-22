// Encode raw RGBA8 images to KTX2/Basis. usage: node encode.mjs jobs.json
// job: { raw, w, h, out, mode: 'etc1s'|'uastc', srgb, normal, mips, quality }
import { readFile, writeFile } from 'node:fs/promises';
import { encodeToKTX2 } from 'ktx2-encoder';

const jobs = JSON.parse(await readFile(process.argv[2], 'utf8'));
for (const j of jobs) {
  const data = new Uint8Array(await readFile(j.raw));
  const out = await encodeToKTX2(new Uint8Array(4), {
    imageDecoder: async () => ({ width: j.w, height: j.h, data }),
    isUASTC: j.mode === 'uastc', generateMipmap: j.mips !== false, isNormalMap: !!j.normal,
    isPerceptual: !!j.srgb, isSetKTX2SRGBTransferFunc: !!j.srgb, needSupercompression: j.mode === 'uastc',
    qualityLevel: j.quality ?? 190, compressionLevel: 1, uastcLDRQualityLevel: 1,
    enableRDO: j.mode === 'uastc' && !!j.rdo, rdoQualityLevel: j.rdo || undefined,
  });
  await writeFile(j.out, out);
  console.log(`${j.out.split('/').pop()} ${j.w}x${j.h} ${j.mode} ${(out.length / 1024) | 0}KB`);
}
