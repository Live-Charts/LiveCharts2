// The .wasm has no cultures, the browser does: this writes the texts of one, as the "culture" of a JSON.

// the scripts that are written from right to left
const RIGHT_TO_LEFT = /^(Arab|Hebr|Syrc|Thaa|Nkoo|Adlm|Rohg|Mand|Samr)$/;

/** Gets the texts of a culture, getCulture('es-ES').months[2] is "marzo". The first day is Sunday. */
export function getCulture(name) {
  let locale;
  try {
    [locale] = Intl.DateTimeFormat.supportedLocalesOf(name);
  } catch {
    // it is not even written as a culture
  }
  if (!locale) throw new Error(`the browser does not have the culture "${name}"`);

  // LiveCharts uses the digits 0 to 9, and the calendar of .NET
  const formatDates = options =>
    new Intl.DateTimeFormat(locale, { ...options, timeZone: 'UTC', calendar: 'gregory', numberingSystem: 'latn' });
  const monthOf = (format, i) => format.formatToParts(Date.UTC(2023, i, 1)).find(part => part.type === 'month')?.value ?? '';
  const getMonths = options => list(12, i => monthOf(formatDates(options), i));
  const getDays = weekday => list(7, i => formatDates({ weekday }).format(Date.UTC(2023, 0, 1 + i))); // 2023-01-01 was a Sunday

  // some languages change a month next to its day, "marzec" and "5 marca"; a browser can write a number there
  const getMonthsWithDay = (month, alone) => {
    const months = getMonths({ month, day: 'numeric' });
    return months.every(x => /\p{L}/u.test(x)) ? months : alone;
  };

  // in Greek, a browser writes the month alone as it is next to a day
  const months = getMonths(/^el\b/.test(locale) ? { month: 'long', year: 'numeric' } : { month: 'long' });
  const shortMonths = getMonths({ month: 'short' });

  return {
    ...getSeparators(locale), months, shortMonths,
    monthsWithDay: getMonthsWithDay('long', months), shortMonthsWithDay: getMonthsWithDay('short', shortMonths),
    days: getDays('long'), shortDays: getDays('short'),
    rightToLeft: RIGHT_TO_LEFT.test(new Intl.Locale(locale).maximize().script)
  };
}

function getSeparators(locale) {
  const parts = new Intl.NumberFormat(locale, { numberingSystem: 'latn' }).formatToParts(123456789012345.5);
  const find = type => parts.find(part => part.type === type)?.value;

  // the digits of each group from the right, 12,34,567 is [3, 2]: the last one repeats, and the first group can be incomplete
  const groupSizes = parts.filter(part => part.type === 'integer').map(part => part.value.length).slice(1).reverse();
  while (groupSizes.length > 1 && groupSizes.at(-1) === groupSizes.at(-2)) groupSizes.pop();

  return { decimal: find('decimal') ?? '.', group: find('group') ?? '', ...(groupSizes.length > 0 && { groupSizes }) };
}

const list = (length, create) => Array.from({ length }, (_, i) => create(i));
