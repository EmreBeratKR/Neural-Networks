import os
import json
import matplotlib.pyplot as plt
import matplotlib.ticker as ticker

folder = "2026-12-23_00-23-03"
gen = 262

script_dir = os.path.dirname(os.path.abspath(__file__))
output_dir = os.path.join(script_dir, "Donkey Kong", folder)
saves_dir = os.path.join(script_dir, "..", "Assets", "DonkeyKong", "Saves", folder)
saves_path = os.path.join(saves_dir, f"gen_{gen}.json")


def fitness_values():
  with open(saves_path, "r") as f:
    data = json.load(f)

  os.makedirs(output_dir, exist_ok=True)

  fitnessValues = data["averageFitnessValues"][:gen]
  num_gens = len(fitnessValues)

  max_val = max(fitnessValues) if fitnessValues else 1.0
  y_max = max_val * 1.05 if max_val > 0 else 1.0

  plt.figure(figsize=(6, 3))
  plt.subplots_adjust(top=0.9, bottom=0.15, left=0.12, right=0.975)
  plt.plot(range(1, num_gens + 1), fitnessValues, marker='.', markersize=1, linewidth=0.5)
  plt.xlabel("Nesil Numarası")
  plt.ylabel("Ortalama Uygunluk Değeri")
  plt.title(f"{num_gens} nesil boyunca Ortalama Uygunluk Değerleri")
  plt.grid(True, linestyle='--', alpha=0.5)

  ax = plt.gca()
  ax.xaxis.set_major_locator(ticker.MaxNLocator(nbins=10, integer=True))
  ax.yaxis.set_major_locator(ticker.MaxNLocator(nbins=10))

  plt.xlim(1, num_gens)
  plt.ylim(0, y_max)
  # plt.show()
  # return
  plt.savefig(os.path.join(output_dir, "mean_fitness_graph.png"), dpi=300)
  plt.clf()
  plt.close()
  print("done average fitness graph over gens")


def best_fitness_values():
  bestValues = []
  for i in range(1, gen + 1):
    gen_path = os.path.join(saves_dir, f"gen_{i}.json")
    with open(gen_path, "r") as f:
      data = json.load(f)
    entities = data.get("entities", [])
    bestValues.append(max((e["fitness"] for e in entities), default=0.0))

  os.makedirs(output_dir, exist_ok=True)

  num_gens = len(bestValues)
  max_val = max(bestValues) if bestValues else 1.0
  y_max = max_val * 1.05 if max_val > 0 else 1.0

  plt.figure(figsize=(6, 3))
  plt.subplots_adjust(top=0.9, bottom=0.15, left=0.12, right=0.975)
  plt.plot(range(1, num_gens + 1), bestValues, marker='.', markersize=1, linewidth=0.5)
  plt.xlabel("Nesil Numarası")
  plt.ylabel("En İyi Uygunluk Değeri")
  plt.title(f"{num_gens} nesil boyunca En İyi Uygunluk Değerleri")
  plt.grid(True, linestyle='--', alpha=0.5)

  ax = plt.gca()
  ax.xaxis.set_major_locator(ticker.MaxNLocator(nbins=10, integer=True))
  ax.yaxis.set_major_locator(ticker.MaxNLocator(nbins=10))

  plt.xlim(1, num_gens)
  plt.ylim(0, y_max)
  # plt.show()
  # return
  plt.savefig(os.path.join(output_dir, "best_fitness_graph.png"), dpi=300)
  plt.clf()
  plt.close()
  print("done best fitness graph over gens")


if __name__ == "__main__":
  fitness_values()
  best_fitness_values()
