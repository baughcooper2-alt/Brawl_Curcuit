"""The game's lamps (Toon.shader: full metal with no roughness gives its own light), for Blender's previews and portraits."""
import bpy


def light(strength=1.5):
    for m in bpy.data.materials:
        n = m.node_tree
        b = next((x for x in n.nodes if x.type == 'BSDF_PRINCIPLED'), None) if n else None
        if not b or not all(b.inputs[k].is_linked for k in ('Base Color', 'Metallic', 'Roughness')):
            continue
        col, met, rough = (b.inputs[k].links[0].from_socket for k in ('Base Color', 'Metallic', 'Roughness'))
        def math(op, x, y):
            q = n.nodes.new('ShaderNodeMath')
            q.operation = op
            for i, v in enumerate((x, y)):
                if hasattr(v, 'links'):
                    n.links.new(v, q.inputs[i])
                else:
                    q.inputs[i].default_value = v
            return q.outputs[0]
        on = math('MULTIPLY', math('GREATER_THAN', met, .9), math('LESS_THAN', rough, .1))
        n.links.new(col, b.inputs['Emission Color'])
        n.links.new(math('MULTIPLY', on, strength), b.inputs['Emission Strength'])
        n.links.new(math('SUBTRACT', met, on), b.inputs['Metallic'])
