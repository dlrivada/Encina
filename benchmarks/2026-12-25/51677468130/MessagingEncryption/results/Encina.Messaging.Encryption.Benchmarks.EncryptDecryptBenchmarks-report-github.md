```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  4.977 μs | 0.0098 μs | 0.0065 μs |  4.979 μs |  1.09 |    0.00 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 20.226 μs | 0.8860 μs | 0.5860 μs | 20.029 μs |  4.43 |    0.12 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     | 3           |  4.050 μs | 0.0157 μs | 0.0093 μs |  4.051 μs |  0.89 |    0.00 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 3           | 14.867 μs | 0.0933 μs | 0.0617 μs | 14.852 μs |  3.26 |    0.01 | 1.5717 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  3.764 μs | 0.0065 μs | 0.0043 μs |  3.764 μs |  0.82 |    0.00 | 0.0114 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     | 3           |  4.565 μs | 0.0071 μs | 0.0047 μs |  4.567 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 3           |  8.399 μs | 0.0208 μs | 0.0138 μs |  8.401 μs |  1.84 |    0.00 | 0.0153 |      - |   2.33 KB |        1.78 |
|                 |            |                |             |             |           |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | MediumRun  | 15             | 2           | 10          |  5.031 μs | 0.0059 μs | 0.0085 μs |  5.034 μs |  1.10 |    0.00 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | MediumRun  | 15             | 2           | 10          | 19.858 μs | 0.0989 μs | 0.1480 μs | 19.820 μs |  4.35 |    0.04 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | MediumRun  | 15             | 2           | 10          |  4.060 μs | 0.0116 μs | 0.0170 μs |  4.060 μs |  0.89 |    0.00 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | MediumRun  | 15             | 2           | 10          | 15.093 μs | 0.1244 μs | 0.1861 μs | 15.080 μs |  3.31 |    0.04 | 1.5717 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | MediumRun  | 15             | 2           | 10          |  3.742 μs | 0.0134 μs | 0.0197 μs |  3.732 μs |  0.82 |    0.01 | 0.0114 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | MediumRun  | 15             | 2           | 10          |  4.566 μs | 0.0122 μs | 0.0167 μs |  4.573 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | MediumRun  | 15             | 2           | 10          |  8.489 μs | 0.0904 μs | 0.1296 μs |  8.407 μs |  1.86 |    0.03 | 0.0153 |      - |   2.33 KB |        1.78 |
