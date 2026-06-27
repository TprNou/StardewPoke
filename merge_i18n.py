
import json
import os

def load_json(path):
    if os.path.exists(path):
        with open(path, 'r', encoding='utf-8') as f:
            try:
                return json.load(f)
            except json.JSONDecodeError:
                print(f"Error decoding {path}")
                return {}
    return {}

def save_json(path, data):
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False, indent=2)

def main():
    pokemon_path = os.path.join('src', 'Resources', 'pokemonlist.json')
    move_path = os.path.join('src', 'Resources', 'movelist.json')
    zh_path = os.path.join('i18n', 'zh-cn.json')
    default_path = os.path.join('i18n', 'default.json')

    pokemon_data = load_json(pokemon_path)
    move_data = load_json(move_path)
    zh_data = load_json(zh_path)
    default_data = load_json(default_path)

    # Merge Pokemon
    for key, value in pokemon_data.items():
        # Key is English name, e.g. "Bulbasaur"
        # We want key: "pokemon.bulbasaur"
        new_key = f"pokemon.{key.lower()}"
        zh_data[new_key] = value
        default_data[new_key] = key

    # Merge Moves
    for key, value in move_data.items():
        # Key is English name, e.g. "Pound"
        new_key = f"move.{key.lower()}"
        zh_data[new_key] = value
        default_data[new_key] = key

    save_json(zh_path, zh_data)
    save_json(default_path, default_data)
    print("Merged successfully")

if __name__ == "__main__":
    main()
