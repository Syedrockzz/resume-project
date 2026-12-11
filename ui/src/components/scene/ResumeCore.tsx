import { useRef } from 'react';
import { useFrame } from '@react-three/fiber';
import { Html } from '@react-three/drei';
import type * as THREE from 'three';

interface ResumeCoreProps {
  label: string;
  reducedMotion: boolean;
}

export function ResumeCore({ label, reducedMotion }: ResumeCoreProps) {
  const meshRef = useRef<THREE.Mesh>(null);
  const ringRef = useRef<THREE.Mesh>(null);

  useFrame((_, delta) => {
    if (reducedMotion) return;
    if (meshRef.current) {
      meshRef.current.rotation.y += delta * 0.25;
    }
    if (ringRef.current) {
      ringRef.current.rotation.z -= delta * 0.18;
    }
  });

  return (
    <group position={[0, 0, 0]}>
      <mesh ref={meshRef}>
        <icosahedronGeometry args={[0.85, 2]} />
        <meshStandardMaterial
          color="#38bdf8"
          emissive="#0284c7"
          emissiveIntensity={0.85}
          roughness={0.25}
          metalness={0.3}
        />
      </mesh>
      <mesh ref={ringRef} rotation={[Math.PI / 2.4, 0.2, 0]}>
        <torusGeometry args={[1.25, 0.025, 12, 64]} />
        <meshBasicMaterial color="#7dd3fc" transparent opacity={0.45} />
      </mesh>
      <Html position={[0, -1.35, 0]} center distanceFactor={10} zIndexRange={[10, 0]}>
        <div className="pointer-events-none whitespace-nowrap rounded-full border border-sky-400/40 bg-slate-950/90 px-2.5 py-0.5 text-[11px] font-semibold tracking-wide text-sky-200 shadow-lg">
          {label}
        </div>
      </Html>
    </group>
  );
}
