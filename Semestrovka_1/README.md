
Семестровая работа №1 по  ОРИС.

Тема сайта: **Коллекционные карточки (KARDS) с панелью администратора**
## Запуск проекта

### 1. Локальный запуск (без Docker)
1. Клонировать репозиторий:
2. Создать базу данных `SemestrBd` c такими настройками:
   `Username=postgres;Password=18041804"`
    после этого применяем  SQL-скрипты

```sql
create table factions  
(  
    id           serial  
        primary key,  
    name         varchar(50) not null  
        unique,  
    display_name jsonb       not null  
);  
  
alter table factions  
    owner to postgres;  
  
create table sets  
(  
    id           serial  
        primary key,  
    code         varchar(30) not null  
        unique,  
    name         jsonb       not null,  
    release_date date  
);  
  
alter table sets  
    owner to postgres;  
  
create table attributes  
(  
    id          serial  
        primary key,  
    slug        varchar(100) not null  
        unique,  
    description jsonb  
);  
  
alter table attributes  
    owner to postgres;  
  
create table cards  
(  
    id             bigserial  
        primary key,  
    card_id        varchar(60) not null  
        unique,  
    import_id      varchar(10) not null,  
    title          jsonb       not null,  
    text           jsonb,  
    type           card_type   not null,  
    rarity         card_rarity not null,  
    faction_id     integer  
        references factions,  
    set_id         integer  
        references sets,  
    attack         integer                  default 0,  
    defense        integer                  default 0,  
    kredits        integer     not null,  
    operation_cost integer                  default 0,  
    is_reserved    boolean                  default false,  
    permanent_pool boolean                  default false,  
    created_at     timestamp with time zone default now(),  
    updated_at     timestamp with time zone default now()  
);  
  
alter table cards  
    owner to postgres;  
  
create index idx_cards_faction  
    on cards (faction_id);  
  
create index idx_cards_set  
    on cards (set_id);  
  
create index idx_cards_rarity  
    on cards (rarity);  
  
create index idx_cards_type  
    on cards (type);  
  
create index idx_cards_kredits  
    on cards (kredits);  
  
create index idx_cards_search_title  
    on cards using gin (title jsonb_path_ops);  
  
create index idx_cards_search_text  
    on cards using gin (text jsonb_path_ops);  
  
create table card_attributes  
(  
    card_id      bigint  not null  
        references cards  
            on delete cascade,  
    attribute_id integer not null  
        references attributes  
            on delete cascade,  
    value        text,  
    primary key (card_id, attribute_id)  
);  
  
alter table card_attributes  
    owner to postgres;  
  
create table decks  
(  
    id         uuid                     default gen_random_uuid() not null  
        primary key,  
    user_id    uuid                                               not null,  
    name       varchar(100)                                       not null,  
    faction_id integer  
        references factions,  
    is_public  boolean                  default false,  
    created_at timestamp with time zone default now(),  
    updated_at timestamp with time zone default now()  
);  
  
alter table decks  
    owner to postgres;  
  
create index idx_decks_user  
    on decks (user_id);  
  
create table deck_cards  
(  
    deck_id  uuid    not null  
        references decks  
            on delete cascade,  
    card_id  bigint  not null  
        references cards  
            on delete cascade,  
    quantity integer not null  
        constraint deck_cards_quantity_check  
            check ((quantity > 0) AND (quantity <= 3)),  
    primary key (deck_id, card_id)  
);  
  
alter table deck_cards  
    owner to postgres;  
  
create index idx_deck_cards_card  
    on deck_cards (card_id);  
  
create table card_images  
(  
    card_id   bigint      not null  
        references cards  
            on delete cascade,  
    lang      varchar(10) not null,  
    image_b64 text,  
    thumb_b64 text,  
    primary key (card_id, lang)  
);  
  
alter table card_images  
    owner to postgres;  
  
create table users  
(  
    login         varchar(50)  not null  
        unique,  
    password_hash varchar(128) not null,  
    created_at    timestamp with time zone default now(),  
    updated_at    timestamp with time zone default now(),  
    id            serial  
        primary key);  
  
alter table users  
    owner to postgres;
```


# Данные для бд лежат в папке "SqlScripts" и в так как они много весят

# Docker — установка и запуск

## 1. Установка Docker

Для работы с проектом необходимо установить Docker Desktop.

1. Перейдите на [официальный сайт Docker](https://www.docker.com/products/docker-desktop/).
    
2. Скачайте Docker Desktop для Windows.
    
3. Запустите установщик и следуйте инструкциям.
    
4. При необходимости включите WSL 2.
    
5. Запустите Docker Desktop и дождитесь запуска Docker Engine.
    

Проверить установку можно через PowerShell:

```
docker --version
```

## 2. Сборка Docker-образа

Откройте терминал в корневой папке проекта, где находится `Dockerfile`, и выполните:

```
docker build -t my-http-server .
```

Проверить созданный образ:

```
docker images
```


## 3. Запуск через Docker Desktop

Также можно использовать графический интерфейс:

1. Откройте Docker Desktop.
    
2. Перейдите в раздел **Images**.
    
3. Найдите образ `my-http-server`.
    
4. Нажмите **Run**.
    
5. В настройках портов укажите:
    
    - Host port: `8888`
        
    - Container port: `8888`
        
6. Запустите контейнер.
Зайдите по адресу http://localhost:8888 или  http://127.0.0.1:8888
## 4. Управление контейнером

Просмотр запущенных контейнеров:

```
docker ps
```

Просмотр всех контейнеров:

```
docker ps -a
```

Просмотр логов:

```
docker logs my-http-server
```

Остановка контейнера:

```
docker stop my-http-server
```

Повторный запуск:

```
docker start my-http-server
```

Удаление контейнера:

```
docker rm my-http-server
```

Удаление образа:

```
docker rmi my-http-server
```


- Добавить возможность добавления картинки
- сделать валидацию админки на фронте и на бэке
- написать тесты для framework и orm
- понять для чего у меня используется куки

## Автор

- **Студент:** Смолянинов Алексей Викторович
- **Группа:** 11-507
- **Дисциплина:** ОРИС
- **Дата сдачи:** 28 ноября 2026 г.