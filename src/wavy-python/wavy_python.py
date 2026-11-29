import pika
import time
import random
from datetime import datetime

# Configuração da ligação ao RabbitMQ
connection = pika.BlockingConnection(pika.ConnectionParameters('localhost'))
channel = connection.channel()

# Declara o exchange (mesmo nome que usas em C#)
exchange_name = 'sensor_data'
channel.exchange_declare(exchange=exchange_name, exchange_type='topic')

# WAVY ID que vamos simular
wavy_id = 'WAVY999'

# Tipos de sensor que vamos enviar
sensor_types = ['Acelerometro', 'Giroscopio']

# Publicar 10 mensagens
for i in range(10):
    sensor = sensor_types[i % len(sensor_types)]
    valor = round(random.uniform(0, 10), 2)
    timestamp = datetime.utcnow().isoformat() + 'Z'

    mensagem = f'{wavy_id}|{sensor}|{valor}|{timestamp}'

    routing_key = f'sensor.{sensor.lower()}'

    channel.basic_publish(
        exchange=exchange_name,
        routing_key=routing_key,
        body=mensagem.encode('utf-8')
    )

    print(f"[WAVY Python] Enviado: {mensagem}")

    time.sleep(1)  # Espera 1 segundo entre mensagens

# Fecha a ligação
connection.close()
