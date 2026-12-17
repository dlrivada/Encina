```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  2.798 μs | 0.0412 μs | 0.0216 μs |  1.14 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 10.694 μs | 0.6007 μs | 0.3574 μs |  4.35 |    0.15 | 11.7645 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  1.853 μs | 0.0614 μs | 0.0406 μs |  0.75 |    0.02 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     |  7.398 μs | 0.3706 μs | 0.2451 μs |  3.01 |    0.10 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  1.629 μs | 0.0363 μs | 0.0240 μs |  0.66 |    0.01 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  2.457 μs | 0.0603 μs | 0.0359 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  4.121 μs | 0.1123 μs | 0.0743 μs |  1.68 |    0.04 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  2.713 μs | 1.0974 μs | 0.0602 μs |  1.11 |    0.02 |  0.2174 |      - |    3656 B |        5.19 |
| Encrypt_Large   | ShortRun   | 3              | 1           |  8.936 μs | 0.4868 μs | 0.0267 μs |  3.66 |    0.03 | 11.7645 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  1.801 μs | 0.2234 μs | 0.0122 μs |  0.74 |    0.01 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | ShortRun   | 3              | 1           |  7.557 μs | 4.4273 μs | 0.2427 μs |  3.10 |    0.09 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  1.655 μs | 0.2712 μs | 0.0149 μs |  0.68 |    0.01 |  0.0248 |      - |     416 B |        0.59 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  2.439 μs | 0.3370 μs | 0.0185 μs |  1.00 |    0.00 |  0.0420 |      - |     704 B |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  4.149 μs | 1.5764 μs | 0.0864 μs |  1.70 |    0.03 |  0.0610 |      - |    1120 B |        1.59 |
