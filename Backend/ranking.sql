begin;

create table if not exists public.gambiarra_runs (
    run_id uuid primary key,
    nickname text not null check (nickname ~ '^[A-Za-z0-9][A-Za-z0-9 _-]{1,15}$'),
    nickname_key text generated always as (lower(nickname)) stored,
    score integer not null,
    submitted_at timestamptz not null default now()
);

alter table public.gambiarra_runs
    drop constraint if exists gambiarra_runs_score_check,
    add constraint gambiarra_runs_score_check check (score >= 0);

-- Nesta tabela score continua sendo a altura em centímetros para os clientes antigos.
alter table public.gambiarra_runs
    add column if not exists piece_count integer check (piece_count >= 0);

create index if not exists gambiarra_best_per_nickname
    on public.gambiarra_runs (nickname_key, score desc, submitted_at, run_id);

alter table public.gambiarra_runs enable row level security;
revoke all on table public.gambiarra_runs from public, anon, authenticated;

create or replace function public.gambiarra_top()
returns table(nickname text, score integer)
language sql stable security definer set search_path = ''
as $$
    select best.nickname, best.score
    from (
        select distinct on (runs.nickname_key)
            runs.nickname, runs.score, runs.submitted_at, runs.run_id
        from public.gambiarra_runs as runs
        order by runs.nickname_key, runs.score desc, runs.submitted_at, runs.run_id
    ) as best
    order by best.score desc, best.submitted_at, best.run_id
    limit 10;
$$;

create or replace function public.gambiarra_submit(p_run uuid, p_name text, p_height integer)
returns table(nickname text, score integer)
language plpgsql security definer set search_path = ''
as $$
begin
    if p_run is null or p_name is null or p_height is null
        or btrim(p_name) !~ '^[A-Za-z0-9][A-Za-z0-9 _-]{1,15}$'
        or p_height < 0
    then
        raise exception 'Resultado inválido' using errcode = '22023';
    end if;
    insert into public.gambiarra_runs (run_id, nickname, score)
    values (p_run, btrim(p_name), p_height)
    on conflict (run_id) do nothing;
    return query select * from public.gambiarra_top();
end;
$$;

revoke all on function public.gambiarra_top() from public, anon, authenticated;
revoke all on function public.gambiarra_submit(uuid, text, integer) from public, anon, authenticated;
grant execute on function public.gambiarra_top() to anon, authenticated;
grant execute on function public.gambiarra_submit(uuid, text, integer) to anon, authenticated;

create or replace function public.gambiarra_top_v2()
returns table(nickname text, score bigint, height integer, pieces integer)
language sql stable security definer set search_path = ''
as $$
    select best.nickname, best.points, best.height, best.piece_count
    from (
        select distinct on (runs.nickname_key)
            runs.nickname, runs.score as height, runs.piece_count,
            runs.score + 25::bigint * coalesce(runs.piece_count, 0) as points,
            runs.submitted_at, runs.run_id
        from public.gambiarra_runs as runs
        order by runs.nickname_key, points desc, runs.score desc, runs.submitted_at, runs.run_id
    ) as best
    order by best.points desc, best.height desc, best.submitted_at, best.run_id
    limit 10;
$$;

create or replace function public.gambiarra_submit_v2(p_run uuid, p_name text, p_height integer, p_pieces integer)
returns table(nickname text, score bigint, height integer, pieces integer)
language plpgsql security definer set search_path = ''
as $$
begin
    if p_run is null or p_name is null or p_height is null or p_pieces is null
        or btrim(p_name) !~ '^[A-Za-z0-9][A-Za-z0-9 _-]{1,15}$'
        or p_height < 0 or p_pieces < 0
    then
        raise exception 'Resultado inválido' using errcode = '22023';
    end if;
    insert into public.gambiarra_runs (run_id, nickname, score, piece_count)
    values (p_run, btrim(p_name), p_height, nullif(p_pieces, 0))
    on conflict (run_id) do nothing;
    return query select * from public.gambiarra_top_v2();
end;
$$;

revoke all on function public.gambiarra_top_v2() from public, anon, authenticated;
revoke all on function public.gambiarra_submit_v2(uuid, text, integer, integer) from public, anon, authenticated;
grant execute on function public.gambiarra_top_v2() to anon, authenticated;
grant execute on function public.gambiarra_submit_v2(uuid, text, integer, integer) to anon, authenticated;

notify pgrst, 'reload schema';
commit;
