```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.13 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.491 μs | 0.0310 μs | 0.0184 μs |  1.04 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 4.099 μs | 0.1195 μs | 0.0791 μs |  1.71 |    0.03 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.395 μs | 0.0514 μs | 0.0340 μs |  1.00 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.475 μs | 0.0271 μs | 0.0179 μs |  1.03 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.565 μs | 0.0114 μs | 0.0060 μs |  0.65 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.539 μs | 0.0462 μs | 0.0305 μs |  1.47 |    0.02 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.403 μs | 0.0237 μs | 0.0157 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.508 μs | 1.1612 μs | 0.0636 μs |  1.03 |    0.02 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 4.060 μs | 1.7270 μs | 0.0947 μs |  1.67 |    0.04 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.454 μs | 0.4501 μs | 0.0247 μs |  1.01 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.757 μs | 8.3297 μs | 0.4566 μs |  1.13 |    0.16 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.653 μs | 0.2454 μs | 0.0135 μs |  0.68 |    0.01 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.510 μs | 0.6669 μs | 0.0366 μs |  1.44 |    0.02 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.436 μs | 0.3316 μs | 0.0182 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
