import { useEffect, useRef } from 'react';
import { useFrame, useThree } from '@react-three/fiber';
import { OrbitControls } from '@react-three/drei';
import * as THREE from 'three';
import type { OrbitControls as OrbitControlsImpl } from 'three-stdlib';
import type { Vec3 } from './layout';

interface CameraRigProps {
  targetPosition: Vec3 | null;
  reducedMotion: boolean;
}

const DEFAULT_CAMERA = new THREE.Vector3(0, 6.5, 13.5);
const DEFAULT_TARGET = new THREE.Vector3(0, 0, 0);

export function CameraRig({ targetPosition, reducedMotion }: CameraRigProps) {
  const controlsRef = useRef<OrbitControlsImpl>(null);
  const { camera } = useThree();
  const desiredCam = useRef(DEFAULT_CAMERA.clone());
  const desiredLook = useRef(DEFAULT_TARGET.clone());
  const animating = useRef(false);

  useEffect(() => {
    if (targetPosition) {
      const targetVec = new THREE.Vector3(...targetPosition);
      const dir = targetVec.clone().normalize();
      if (dir.lengthSq() === 0) dir.set(0, 0, 1);
      desiredLook.current.copy(targetVec).multiplyScalar(0.55);
      desiredCam.current.copy(targetVec).addScaledVector(dir, 5.5).add(new THREE.Vector3(0, 2.2, 0));
    } else {
      desiredLook.current.copy(DEFAULT_TARGET);
      desiredCam.current.copy(DEFAULT_CAMERA);
    }

    if (reducedMotion) {
      camera.position.copy(desiredCam.current);
      if (controlsRef.current) {
        controlsRef.current.target.copy(desiredLook.current);
        controlsRef.current.update();
      }
      animating.current = false;
    } else {
      animating.current = true;
    }
  }, [targetPosition, reducedMotion, camera]);

  useFrame((_, delta) => {
    if (!animating.current || reducedMotion || !controlsRef.current) return;

    const alpha = Math.min(1, delta * 3.5);
    camera.position.lerp(desiredCam.current, alpha);
    controlsRef.current.target.lerp(desiredLook.current, alpha);
    controlsRef.current.update();

    if (camera.position.distanceTo(desiredCam.current) < 0.05) {
      animating.current = false;
    }
  });

  return (
    <OrbitControls
      ref={controlsRef}
      enableDamping={!reducedMotion}
      dampingFactor={0.07}
      minDistance={4}
      maxDistance={24}
      onStart={() => {
        animating.current = false;
      }}
    />
  );
}
