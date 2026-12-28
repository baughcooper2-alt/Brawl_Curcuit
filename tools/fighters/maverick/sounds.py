"""Maverick's name, said by the announcer: this computer's own speech (Windows), a placeholder for a recorded voice. The recipe is Jackpot's."""
import importlib.util
import os

J = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../jackpot/sounds.py')
spec = importlib.util.spec_from_file_location('jackpot_sounds', J)
j = importlib.util.module_from_spec(spec)
spec.loader.exec_module(j)
if __name__ == '__main__':
    for f, text in ('maverick', 'Maverick!'), ('maverick_wins', 'Maverick wins!'):
        x = j.speak(text)
        j.save('announcer/' + f, j.room(x + 0.35 * j.band(x, 80, 260), 0.5, 0.2), 0.9)
