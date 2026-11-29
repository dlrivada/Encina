```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  4.434 μs | 0.0274 μs | 0.0163 μs |  1.14 |    0.01 | 0.1450 |      - |    3688 B |        5.01 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 23.443 μs | 0.3356 μs | 0.1997 μs |  6.04 |    0.06 | 7.8125 | 1.7090 |  197226 B |      267.97 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  3.122 μs | 0.0256 μs | 0.0169 μs |  0.80 |    0.01 | 0.0954 |      - |    2416 B |        3.28 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 17.790 μs | 3.2320 μs | 2.1378 μs |  4.58 |    0.53 | 5.2185 | 0.6409 |  131441 B |      178.59 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  2.711 μs | 0.0116 μs | 0.0069 μs |  0.70 |    0.00 | 0.0153 |      - |     448 B |        0.61 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  3.884 μs | 0.0381 μs | 0.0252 μs |  1.00 |    0.01 | 0.0229 |      - |     736 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 3           |  6.701 μs | 0.0230 μs | 0.0152 μs |  1.73 |    0.01 | 0.0458 |      - |    1184 B |        1.61 |
|                 |            |                |             |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | MediumRun  | 15             | 2           | 10          |  4.449 μs | 0.0283 μs | 0.0424 μs |  1.15 |    0.01 | 0.1450 |      - |    3688 B |        5.01 |
| Encrypt_Large   | MediumRun  | 15             | 2           | 10          | 30.161 μs | 0.8196 μs | 1.1754 μs |  7.77 |    0.30 | 7.8125 | 1.7090 |  197226 B |      267.97 |
| Decrypt_Medium  | MediumRun  | 15             | 2           | 10          |  3.220 μs | 0.0182 μs | 0.0272 μs |  0.83 |    0.01 | 0.0954 |      - |    2416 B |        3.28 |
| Decrypt_Large   | MediumRun  | 15             | 2           | 10          | 19.612 μs | 0.3055 μs | 0.4573 μs |  5.06 |    0.12 | 5.2185 | 0.6409 |  131441 B |      178.59 |
| Decrypt_Short   | MediumRun  | 15             | 2           | 10          |  2.772 μs | 0.0126 μs | 0.0177 μs |  0.71 |    0.00 | 0.0153 |      - |     448 B |        0.61 |
| Encrypt_Short   | MediumRun  | 15             | 2           | 10          |  3.880 μs | 0.0062 μs | 0.0087 μs |  1.00 |    0.00 | 0.0229 |      - |     736 B |        1.00 |
| Roundtrip_Short | MediumRun  | 15             | 2           | 10          |  6.821 μs | 0.0454 μs | 0.0665 μs |  1.76 |    0.02 | 0.0458 |      - |    1184 B |        1.61 |
