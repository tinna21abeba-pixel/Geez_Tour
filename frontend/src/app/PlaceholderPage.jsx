export default function PlaceholderPage({ title }) {
  return (
    <div className="mx-auto max-w-6xl px-4 py-10">
      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <h1 className="text-2xl font-bold text-brand-green">{title}</h1>
        <p className="mt-2 text-sm text-stone-600">
          This section will be implemented in the upcoming steps.
        </p>
      </div>
    </div>
  );
}
