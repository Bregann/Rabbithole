import { SoulseekState } from '@/interfaces/api/enums/SoulseekState'

export interface GetSoulseekStatusDto {
  state: SoulseekState
  /** The Soulseek server, while connected */
  server: string | null
}
