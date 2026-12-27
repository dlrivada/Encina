```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  4.507 μs | 0.0768 μs | 0.0508 μs |  1.00 |    0.02 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 11.916 μs | 0.8042 μs | 0.5319 μs |  2.65 |    0.12 | 11.7645 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  3.832 μs | 0.1361 μs | 0.0900 μs |  0.85 |    0.02 |  0.1793 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           |  9.923 μs | 0.3605 μs | 0.2384 μs |  2.20 |    0.06 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  3.574 μs | 0.0237 μs | 0.0157 μs |  0.79 |    0.01 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  4.505 μs | 0.0980 μs | 0.0648 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 3           |  7.923 μs | 0.2624 μs | 0.1736 μs |  1.76 |    0.04 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | MediumRun  | 15             | 2           | 10          |  4.720 μs | 0.0824 μs | 0.1207 μs |  1.07 |    0.03 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | MediumRun  | 15             | 2           | 10          | 12.159 μs | 0.2224 μs | 0.3260 μs |  2.76 |    0.08 | 11.7645 | 193.19 KB |      148.07 |
| Decrypt_Medium  | MediumRun  | 15             | 2           | 10          |  3.888 μs | 0.0442 μs | 0.0662 μs |  0.88 |    0.02 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | MediumRun  | 15             | 2           | 10          | 10.056 μs | 0.1117 μs | 0.1637 μs |  2.28 |    0.05 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | MediumRun  | 15             | 2           | 10          |  3.619 μs | 0.0324 μs | 0.0485 μs |  0.82 |    0.02 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | MediumRun  | 15             | 2           | 10          |  4.406 μs | 0.0457 μs | 0.0683 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | MediumRun  | 15             | 2           | 10          |  7.862 μs | 0.1629 μs | 0.2387 μs |  1.78 |    0.06 |  0.1373 |   2.33 KB |        1.78 |
