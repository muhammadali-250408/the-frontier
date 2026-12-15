// The one game clock. 1 real second = timeScale game seconds (default 60: a day lasts 24 real minutes).
export function createClock(game, startHour = 9) {
  const clock = {
    hours: startHour, day: 1, timeScale: 60, dtGame: 0, paused: false,
    get isNight() { return this.hours < 6 || this.hours >= 19.5; },
    get totalHours() { return (this.day - 1) * 24 + this.hours; },
    skipHours(h) { advance(h * 3600); },
    label() {
      const h = Math.floor(this.hours), m = Math.floor((this.hours - h) * 60);
      return `Day ${this.day}, ${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`;
    },
    update(dt) { if (this.paused) { this.dtGame = 0; return; } advance(dt * this.timeScale); },
  };
  function advance(gameSeconds) {
    clock.dtGame = gameSeconds;
    clock.hours += gameSeconds / 3600;
    while (clock.hours >= 24) { clock.hours -= 24; clock.day++; }
  }
  return clock;
}
