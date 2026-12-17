import { useFavorites } from './useFavorites';

export default function FavoriteButton({ targetType, targetId, showLabel = false, className = '' }) {
  const { isFavorited, toggleFavorite, isPending } = useFavorites();
  const saved = isFavorited(targetType, targetId);

  function handleClick(event) {
    event.preventDefault();
    event.stopPropagation();
    toggleFavorite(targetType, targetId);
  }

  return (
    <button
      type="button"
      onClick={handleClick}
      disabled={isPending}
      aria-label={saved ? 'Remove from favorites' : 'Save to favorites'}
      aria-pressed={saved}
      className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1.5 text-xs font-semibold shadow-sm transition ${
        saved
          ? 'border-red-200 bg-white text-red-600 hover:bg-red-50'
          : 'border-stone-200 bg-white/95 text-stone-700 hover:border-red-200 hover:text-red-600'
      } ${className}`}
    >
      <svg
        viewBox="0 0 24 24"
        fill={saved ? 'currentColor' : 'none'}
        stroke="currentColor"
        strokeWidth="2"
        className="h-4 w-4"
        aria-hidden="true"
      >
        <path
          strokeLinecap="round"
          strokeLinejoin="round"
          d="M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z"
        />
      </svg>
      {showLabel && <span>{saved ? 'Saved' : 'Save'}</span>}
    </button>
  );
}
