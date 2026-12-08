export interface GetWrapUpYearsDto {
  /** The years with listens, newest first */
  years: WrapUpYearItem[]
  /** True while the user's earlier listens are still to be copied from ListenBrainz */
  importingListenBrainz: boolean
}

export interface WrapUpYearItem {
  year: number
  listenCount: number
}
