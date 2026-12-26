// There is no server behind the demo, so the export link is turned into a local download.
document.addEventListener('click', async (e) => {
  const a = e.target.closest && e.target.closest('a[href^="export/invoices.csv"]');
  if (!a) return;
  e.preventDefault();
  e.stopPropagation();
  const q = new URL(a.href).searchParams;
  const csv = await DotNet.invokeMethodAsync('InvoiceDesk.Demo', 'Csv', q.get('from'), q.get('to'), q.get('customer') || '');
  const link = document.createElement('a');
  link.href = URL.createObjectURL(new Blob([csv], { type: 'text/csv' }));
  link.download = 'invoices.csv';
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}, true);
