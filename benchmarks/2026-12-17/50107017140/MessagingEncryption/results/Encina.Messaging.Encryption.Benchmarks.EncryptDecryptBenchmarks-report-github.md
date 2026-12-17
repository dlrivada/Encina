```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.779 μs | 0.0706 μs | 0.0369 μs |  1.13 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 10.717 μs | 0.4577 μs | 0.3028 μs |  4.36 |    0.12 | 11.7645 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.850 μs | 0.0745 μs | 0.0492 μs |  0.75 |    0.02 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     |  8.307 μs | 0.4766 μs | 0.3152 μs |  3.38 |    0.13 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.590 μs | 0.0279 μs | 0.0166 μs |  0.65 |    0.01 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.455 μs | 0.0296 μs | 0.0196 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  4.068 μs | 0.0923 μs | 0.0549 μs |  1.66 |    0.02 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.793 μs | 0.5267 μs | 0.0289 μs |  1.14 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 11.098 μs | 1.9603 μs | 0.1075 μs |  4.54 |    0.06 | 11.7645 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.840 μs | 0.0926 μs | 0.0051 μs |  0.75 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           |  8.455 μs | 2.7731 μs | 0.1520 μs |  3.46 |    0.06 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.587 μs | 0.1148 μs | 0.0063 μs |  0.65 |    0.01 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.443 μs | 0.5067 μs | 0.0278 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  4.062 μs | 0.8666 μs | 0.0475 μs |  1.66 |    0.02 |  0.0610 |      - |    1120 B |        1.59 |
