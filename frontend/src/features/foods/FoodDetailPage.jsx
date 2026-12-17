import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { foodsApi } from './foodsApi';
import FavoriteButton from '../favorites/FavoriteButton';
import AddToTripButton from '../trips/AddToTripButton';
import { resolveMediaUrl } from '../../services/apiClient';

export default function FoodDetailPage() {
  const { slug } = useParams();
  const [imageError, setImageError] = useState(false);

  useEffect(() => {
    setImageError(false);
  }, [slug]);

  const { data: food, isLoading, isError, error } = useQuery({
    queryKey: ['food', slug],
    queryFn: () => foodsApi.getBySlug(slug),
    retry: false
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-5xl px-4 py-10">
        <p className="text-sm text-stone-600">Loading food details...</p>
      </div>
    );
  }

  if (isError || !food) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-2xl font-bold text-stone-900">Food Not Found</h1>
          <p className="mt-2 text-sm text-stone-600">{error?.message || 'Unable to load food details.'}</p>
          <Link
            to="/foods"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white"
          >
            Back to Foods
          </Link>
        </div>
      </div>
    );
  }

  const cover = food.images?.[0];
  const coverSrc = resolveMediaUrl(cover?.url);

  return (
    <div className="mx-auto max-w-5xl px-4 py-10">
      <Link to="/foods" className="text-sm font-medium text-brand-green hover:underline">
        Back to Traditional Foods
      </Link>

      <article className="mt-4 overflow-hidden rounded-xl border border-stone-200 bg-white">
        <div className="h-72 w-full bg-brand-green sm:h-96">
          {coverSrc && !imageError ? (
            <img
              src={coverSrc}
              alt={cover.altText || food.name}
              onError={() => setImageError(true)}
              className="h-full w-full object-cover"
            />
          ) : (
            <div className="flex h-full w-full flex-col justify-end bg-brand-green p-8 text-white">
              <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
                Ethiopian Cuisine
              </span>
              <h2 className="mt-1 text-3xl font-bold">{food.name}</h2>
            </div>
          )}
        </div>

        <div className="p-6 sm:p-8">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <div className="flex flex-wrap items-center gap-2">
              {(food.dietaryTags || []).map((tag) => (
                <span
                  key={tag.id}
                  className="rounded-md bg-brand-cream px-2.5 py-1 text-xs font-semibold text-brand-earth"
                >
                  {tag.name}
                </span>
              ))}
            </div>
            <div className="flex flex-wrap items-center gap-3">
              <FavoriteButton targetType="Food" targetId={food.id} showLabel />
              <AddToTripButton targetType="Food" targetId={food.id} targetName={food.name} />
            </div>
          </div>

          <h1 className="mt-3 text-3xl font-bold text-stone-900">{food.name}</h1>
          <p className="mt-3 text-base text-stone-700">{food.description}</p>

          <div className="mt-6 rounded-xl bg-stone-50 p-5">
            <h2 className="text-base font-bold text-brand-green">Cultural Background</h2>
            <p className="mt-2 whitespace-pre-line text-sm leading-relaxed text-stone-700">
              {food.culturalBackground}
            </p>
          </div>

          {food.ingredients && food.ingredients.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Key Ingredients</h2>
              <div className="mt-3 flex flex-wrap gap-2">
                {food.ingredients.map((ingredient) => (
                  <span
                    key={ingredient}
                    className="rounded-full border border-stone-200 bg-brand-cream px-3 py-1 text-xs font-medium text-stone-800"
                  >
                    {ingredient}
                  </span>
                ))}
              </div>
            </div>
          )}

          {food.destinations && food.destinations.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Popular Destinations for This Dish</h2>
              <div className="mt-3 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                {food.destinations.map((dest) => (
                  <Link
                    key={dest.id}
                    to={`/destinations/${dest.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <p className="text-xs font-semibold uppercase text-brand-earth">{dest.region}</p>
                    <p className="mt-1 font-bold text-stone-900">{dest.name}</p>
                  </Link>
                ))}
              </div>
            </div>
          )}

          {food.restaurants && food.restaurants.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Where to Try It</h2>
              <div className="mt-3 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                {food.restaurants.map((rest) => (
                  <Link
                    key={rest.id}
                    to={`/restaurants/${rest.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <div className="flex items-center justify-between text-xs">
                      <span className="font-semibold text-brand-earth">{rest.destinationName}</span>
                      <span className="font-semibold text-brand-green">
                        Rating {Number(rest.averageRating).toFixed(1)}
                      </span>
                    </div>
                    <p className="mt-1 font-bold text-stone-900">{rest.name}</p>
                    <p className="mt-1 text-xs text-stone-500">
                      Price level: {'$'.repeat(rest.priceLevel)}
                    </p>
                  </Link>
                ))}
              </div>
            </div>
          )}
        </div>
      </article>
    </div>
  );
}
