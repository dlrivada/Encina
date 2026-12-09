```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.354 μs | 0.0849 μs | 0.0562 μs |  1.13 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 15.652 μs | 0.4329 μs | 0.2863 μs |  5.27 |    0.09 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.224 μs | 0.0264 μs | 0.0175 μs |  0.75 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 12.160 μs | 0.2260 μs | 0.1345 μs |  4.09 |    0.04 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.129 μs | 0.0113 μs | 0.0075 μs |  0.72 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.970 μs | 0.0116 μs | 0.0077 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  5.427 μs | 0.0255 μs | 0.0169 μs |  1.83 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  3.704 μs | 0.1285 μs | 0.0070 μs |  1.23 |    0.01 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 16.271 μs | 4.0532 μs | 0.2222 μs |  5.42 |    0.08 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  2.305 μs | 0.1117 μs | 0.0061 μs |  0.77 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 12.530 μs | 2.5412 μs | 0.1393 μs |  4.18 |    0.05 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.924 μs | 0.3549 μs | 0.0195 μs |  0.64 |    0.01 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  3.000 μs | 0.4942 μs | 0.0271 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  5.422 μs | 0.4067 μs | 0.0223 μs |  1.81 |    0.02 |  0.0610 |      - |    1120 B |        1.59 |
