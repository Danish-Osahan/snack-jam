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

  tryAssign(truckId: string): number | null {
    const idx = this.slots.findIndex((s) => s === null);
    if (idx === -1) return null;
    this.slots[idx] = truckId;
    return idx;
  }

  release(bayIndex: number): void {
    if (bayIndex < 0 || bayIndex >= this.slots.length) return;
    this.slots[bayIndex] = null;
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
