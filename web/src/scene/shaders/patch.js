/** Swaps three.js' own shader chunks for ours. `patches` maps the text to find to its replacement. */
export function patchShader(source, patches) {
  for (const [chunk, replacement] of Object.entries(patches)) source = source.replace(chunk, replacement);
  return source;
}
