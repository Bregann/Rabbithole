import { BlockedItemKind } from '@/interfaces/api/enums/BlockedItemKind'

export interface GetBlockedDto {
  items: NotForMeItem[]
}

export interface NotForMeItem {
  id: number
  kind: BlockedItemKind
  navidromeId: string
  name: string
  /** Songs only */
  artistName: string | null
  createdAt: string
}
