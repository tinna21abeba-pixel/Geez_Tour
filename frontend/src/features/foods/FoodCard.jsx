import { useState } from 'react';
import { Link } from 'react-router-dom';
import FavoriteButton from '../favorites/FavoriteButton';
import { resolveMediaUrl } from '../../services/apiClient';

export default function FoodCard({ food }) {
  const [imageError, setImageError] = useState(false);
  const cover = food.images?.[0];
  const coverSrc = resolveMediaUrl(cover?.url);
  const tags = food.dietaryTags || [];

  return (
    <Link
      to={`/foods/${food.slug}`}
      className="flex flex-col overflow-hidden rounded-xl border border-stone-200 bg-white transition hover:border-brand-gold"
    >
      <div className="relative h-44 w-full bg-brand-green">
        <div className="absolute right-3 top-3 z-10">
          <FavoriteButton targetType="Food" targetId={food.id} />
        </div>
        {coverSrc && !imageError ? (
          <img
            src={coverSrc}
            alt={cover.altText || food.name}
            loading="lazy"
            onError={() => setImageError(true)}
            className="h-full w-full object-cover"
          />
        ) : (
          <div className="flex h-full w-full flex-col justify-end bg-brand-green p-4 text-white">
            <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
              Traditional Food
            </span>
            <span className="text-lg font-bold">{food.name}</span>
          </div>
        )}
      </div>

      <div className="flex flex-1 flex-col p-5">
        <h3 className="text-lg font-bold text-stone-900">{food.name}</h3>
        <p className="mt-1.5 line-clamp-2 flex-1 text-sm text-stone-600">{food.description}</p>

        {tags.length > 0 && (
          <div className="mt-3 flex flex-wrap gap-1.5">
            {tags.map((tag) => (
              <span
                key={tag.id}
                className="rounded-md bg-brand-cream px-2 py-0.5 text-xs font-medium text-brand-earth"
              >
                {tag.name}
              </span>
            ))}
          </div>
        )}

        <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-stone-100 pt-3 text-xs text-stone-500">
          <span>{food.isFastingFriendly ? 'Fasting-friendly' : 'Traditional dish'}</span>
          <span className="font-semibold text-brand-green">Explore dish</span>
        </div>
      </div>
    </Link>
  );
}
