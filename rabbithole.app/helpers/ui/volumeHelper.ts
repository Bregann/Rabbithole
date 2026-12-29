import { VolumeMode } from '@/interfaces/player/VolumeMode'

export const volumeModes: VolumeMode[] = ['Off', 'Quiet', 'Normal', 'Loud']

export const volumeModeDescriptions: Record<VolumeMode, string> = {
  Off: 'Every song plays at the volume it was made at',
  Quiet: 'Loud songs come down to meet the quiet ones. Changes the sound the least',
  Normal: 'Loud songs come down and quiet ones come up, to meet in the middle',
  Loud: 'Quiet songs come up the most. Good in the car or somewhere noisy, but less punchy',
}
