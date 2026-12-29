// A chart has no time zones, as in C#: its dates are the date and the hour that the user sees in a Date.

const TICKS_OF_1970 = 621355968000000000, TICKS_OF_A_MILLISECOND = 10000;

/** The Date of some milliseconds that were counted without a time zone. */
export function toDate(milliseconds) {
  const utc = new Date(Math.round(milliseconds));
  const date = new Date(2000, 0, 1, utc.getUTCHours(), utc.getUTCMinutes(), utc.getUTCSeconds(), utc.getUTCMilliseconds());
  date.setFullYear(utc.getUTCFullYear(), utc.getUTCMonth(), utc.getUTCDate());
  // the hour again, it could be missing in the day of the constructor or in the final one
  date.setHours(utc.getUTCHours(), utc.getUTCMinutes(), utc.getUTCSeconds(), utc.getUTCMilliseconds());
  return date;
}

/** The number of a Date in an axis, its ticks in .NET. */
export function toTicks(date) {
  const milliseconds = new Date(0).setUTCFullYear(date.getFullYear(), date.getMonth(), date.getDate()) +
    ((date.getHours() * 60 + date.getMinutes()) * 60 + date.getSeconds()) * 1000 + date.getMilliseconds();

  return milliseconds * TICKS_OF_A_MILLISECOND + TICKS_OF_1970;
}

/** Writes a value for the .wasm. A date starts with "@", then it is also a date when it is read again. */
export const toJson = value => JSON.stringify(withDates(value));

/** Reads a value of the .wasm. */
export const fromJson = json => JSON.parse(json, json.includes('"@') ? readDate : undefined);

function readDate(_, value) {
  const parts = typeof value === 'string' && /^@(\d{4})-(\d\d)-(\d\d)T(\d\d):(\d\d):(\d\d)(\.\d+)?$/.exec(value);
  if (!parts) return value;

  const [year, month, day, hours, minutes, seconds] = parts.slice(1, 7).map(Number);
  return toDate(
    new Date(0).setUTCFullYear(year, month - 1, day) + ((hours * 60 + minutes) * 60 + seconds) * 1000 + Number(parts[7] ?? 0) * 1000);
}

// JSON.stringify writes the hour of UTC. Only the objects that have a date are copied.
function withDates(value) {
  if (value === null || typeof value !== 'object') return value;
  if (value instanceof Date) return writeDate(value);
  if (ArrayBuffer.isView(value)) return Array.from(value);
  if (typeof value.toJSON === 'function') return withDates(value.toJSON());

  let copy = null;
  for (const name of Object.keys(value)) {
    const item = value[name];
    if (item === null || typeof item !== 'object') continue;

    const written = withDates(item);
    if (written === item) continue;

    copy ??= Array.isArray(value) ? value.slice() : { ...value };
    copy[name] = written;
  }

  return copy ?? value;
}

function writeDate(date) {
  const year = date.getFullYear();
  if (!(year >= 1 && year <= 9999)) throw new RangeError(`a chart can not have the date ${date}`);

  const pad = (number, length = 2) => String(number).padStart(length, '0');
  return `@${pad(year, 4)}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T` +
    `${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}.${pad(date.getMilliseconds(), 3)}`;
}
