import { useRef, useState } from 'react';
import { useFrame } from '@react-three/fiber';
import { Html } from '@react-three/drei';
import type * as THREE from 'three';
import { getSectionColor, type Vec3 } from './layout';

interface SectionNodeProps {
  label: string;
  section: string;
  position: Vec3;
  isSelected?: boolean;
  isHighlighted?: boolean;
  reducedMotion: boolean;
  onSelect?: () => void;
}

export function SectionNode({
  label,
  section,
  position,
  isSelected = false,
  isHighlighted = false,
  reducedMotion,
  onSelect,
}: SectionNodeProps) {
  const meshRef = useRef<THREE.Mesh>(null);
  const [hovered, setHovered] = useState(false);
  const color = getSectionColor(section);
  const active = isSelected || isHighlighted || hovered;

  useFrame((state) => {
    if (!meshRef.current) return;
    const targetScale = active ? 1.35 : 1.0;
    meshRef.current.scale.lerp(
      { x: targetScale, y: targetScale, z: targetScale } as THREE.Vector3,
      reducedMotion ? 1 : 0.15
    );
    if (!reducedMotion) {
      meshRef.current.position.y = Math.sin(state.clock.elapsedTime * 1.4 + position[0]) * 0.08;
    }
  });

  return (
    <group position={position}>
      <mesh
        ref={meshRef}
        onClick={(e) => {
          e.stopPropagation();
          onSelect?.();
        }}
        onPointerOver={(e) => {
          e.stopPropagation();
          setHovered(true);
          document.body.style.cursor = onSelect ? 'pointer' : 'auto';
        }}
        onPointerOut={() => {
          setHovered(false);
          document.body.style.cursor = 'auto';
        }}
      >
        <sphereGeometry args={[0.34, 24, 24]} />
        <meshStandardMaterial
          color={color}
          emissive={color}
          emissiveIntensity={active ? 1.2 : 0.45}
          roughness={0.3}
          metalness={0.2}
        />
      </mesh>
      <Html position={[0, 0.55, 0]} center distanceFactor={11} zIndexRange={[10, 0]}>
        <button
          type="button"
          onClick={onSelect}
          className={`whitespace-nowrap rounded-md border px-2 py-0.5 text-[11px] font-medium capitalize transition ${
            active
              ? 'border-white/70 bg-slate-900 text-white shadow-md shadow-sky-500/20'
              : 'border-slate-700/80 bg-slate-950/85 text-slate-300 hover:border-slate-500'
          }`}
        >
          {label}
        </button>
      </Html>
    </group>
  );
}
