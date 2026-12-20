```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  4.219 μs | 0.0714 μs | 0.0472 μs |  4.201 μs |  1.05 |    0.01 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 29.564 μs | 0.1482 μs | 0.0980 μs | 29.559 μs |  7.37 |    0.03 | 11.7493 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  2.897 μs | 0.0240 μs | 0.0159 μs |  2.893 μs |  0.72 |    0.00 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 24.956 μs | 0.2638 μs | 0.1745 μs | 24.933 μs |  6.22 |    0.04 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  2.514 μs | 0.0206 μs | 0.0137 μs |  2.509 μs |  0.63 |    0.00 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  4.013 μs | 0.0139 μs | 0.0073 μs |  4.012 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 3           |  6.970 μs | 0.0322 μs | 0.0213 μs |  6.967 μs |  1.74 |    0.01 |  0.0610 |      - |    1120 B |        1.59 |
|                 |            |                |             |             |           |           |           |           |       |         |         |        |           |             |
| Encrypt_Medium  | MediumRun  | 15             | 2           | 10          |  4.449 μs | 0.1718 μs | 0.2518 μs |  4.247 μs |  1.13 |    0.07 |  0.2136 |      - |    3656 B |        5.19 |
| Encrypt_Large   | MediumRun  | 15             | 2           | 10          | 29.782 μs | 0.2013 μs | 0.2951 μs | 29.791 μs |  7.57 |    0.17 | 11.7188 |      - |  197195 B |      280.11 |
| Decrypt_Medium  | MediumRun  | 15             | 2           | 10          |  2.878 μs | 0.0167 μs | 0.0239 μs |  2.874 μs |  0.73 |    0.02 |  0.1411 |      - |    2384 B |        3.39 |
| Decrypt_Large   | MediumRun  | 15             | 2           | 10          | 24.758 μs | 0.1835 μs | 0.2746 μs | 24.750 μs |  6.29 |    0.14 |  7.8430 | 0.9766 |  131410 B |      186.66 |
| Decrypt_Short   | MediumRun  | 15             | 2           | 10          |  2.623 μs | 0.0851 μs | 0.1274 μs |  2.628 μs |  0.67 |    0.03 |  0.0229 |      - |     416 B |        0.59 |
| Encrypt_Short   | MediumRun  | 15             | 2           | 10          |  3.938 μs | 0.0532 μs | 0.0797 μs |  3.945 μs |  1.00 |    0.00 |  0.0381 |      - |     704 B |        1.00 |
| Roundtrip_Short | MediumRun  | 15             | 2           | 10          |  6.462 μs | 0.0271 μs | 0.0388 μs |  6.467 μs |  1.64 |    0.03 |  0.0610 |      - |    1120 B |        1.59 |
