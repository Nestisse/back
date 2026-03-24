import csv
import json

def convertir_csv_en_json(fichier_entree, fichier_sortie):
    fingerprints = []
    
    try:
        # 1. Lecture du CSV
        with open(fichier_entree, mode='r', encoding='utf-8') as csv_file:
            reader = csv.DictReader(csv_file)
            for row in reader:
                fingerprints.append({
                    "token": int(row['Token']),
                    "anchorTime": int(row['AnchorTime'])
                })
        
        # 2. Écriture du JSON avec formatage spécifique (une entrée par ligne)
        with open(fichier_sortie, 'w', encoding='utf-8') as json_file:
            json_file.write("{\n")
            json_file.write('  "fingerprints": [\n')
            
            # On boucle pour écrire chaque dictionnaire sur une seule ligne
            for i, entry in enumerate(fingerprints):
                line = f'    {{ "token": {entry["token"]}, "anchorTime": {entry["anchorTime"]} }}'
                # On ajoute une virgule sauf pour la dernière ligne
                if i < len(fingerprints) - 1:
                    line += ","
                json_file.write(line + "\n")
            
            json_file.write("  ]\n")
            json_file.write("}\n")
            
        print(f"Terminé ! {len(fingerprints)} entrées enregistrées dans '{fichier_sortie}'")

    except Exception as e:
        print(f"Erreur : {e}")
        
# Lancement du script
convertir_csv_en_json('./Data/Query/titeuf.csv', './tmp/requete.json')