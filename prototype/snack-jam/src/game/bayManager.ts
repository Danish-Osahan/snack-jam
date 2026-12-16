export class BayManager {
  private slots: (string | null)[];

  constructor(initialBays: number) {
    this.slots = Array.from({ length: initialBays }, () => null);
  }

  get capacity(): number {
    return this.slots.length;
  }

  occupiedCount(): number {
    return this.slots.filter((s) => s !== null).length;
  }

  isFull(): boolean {
    return this.occupiedCount() === this.capacity;
  }

  /**
   * Assign truck to preferIndex if free, otherwise the lowest free bay.
   * Preferring a color-matched scoop column keeps multi-column levels solvable.
   */
  tryAssign(truckId: string, preferIndex?: number): number | null {
    if (
      preferIndex !== undefined &&
      preferIndex >= 0 &&
      preferIndex < this.slots.length &&
      this.slots[preferIndex] === null
    ) {
      this.slots[preferIndex] = truckId;
      return preferIndex;
    }
    const idx = this.slots.findIndex((s) => s === null);
    if (idx === -1) return null;
    this.slots[idx] = truckId;
    return idx;
  }

  isSlotFree(index: number): boolean {
    return index >= 0 && index < this.slots.length && this.slots[index] === null;
  }

  release(bayIndex: number): void {
    if (bayIndex < 0 || bayIndex >= this.slots.length) return;
    this.slots[bayIndex] = null;
  }

  clone(): BayManager {
    const b = new BayManager(0);
    b.slots = [...this.slots];
    return b;
  }

  addBay(): void {
    this.slots.push(null);
  }

  listOccupied(): { bayIndex: number; truckId: string }[] {
    const out: { bayIndex: number; truckId: string }[] = [];
    this.slots.forEach((id, bayIndex) => {
      if (id) out.push({ bayIndex, truckId: id });
    });
    return out;
  }
}
