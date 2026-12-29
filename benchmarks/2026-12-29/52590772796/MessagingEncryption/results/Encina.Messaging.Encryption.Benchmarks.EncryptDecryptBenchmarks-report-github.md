```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.217 μs | 0.1202 μs | 0.0715 μs |  1.12 |    0.01 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 20.138 μs | 0.1909 μs | 0.1263 μs |  3.62 |    0.03 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.986 μs | 0.0668 μs | 0.0442 μs |  0.90 |    0.01 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 15.233 μs | 0.1811 μs | 0.1198 μs |  2.73 |    0.03 | 1.5564 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.590 μs | 0.0321 μs | 0.0191 μs |  0.82 |    0.01 | 0.0076 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.570 μs | 0.0472 μs | 0.0312 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 10.248 μs | 0.0717 μs | 0.0375 μs |  1.84 |    0.01 | 0.0153 |      - |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  6.103 μs | 0.3991 μs | 0.0219 μs |  1.09 |    0.01 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 20.092 μs | 1.2932 μs | 0.0709 μs |  3.59 |    0.02 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.918 μs | 0.6973 μs | 0.0382 μs |  0.88 |    0.01 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 15.169 μs | 1.1162 μs | 0.0612 μs |  2.71 |    0.01 | 1.5564 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  4.655 μs | 0.2817 μs | 0.0154 μs |  0.83 |    0.00 | 0.0076 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  5.594 μs | 0.4566 μs | 0.0250 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 10.384 μs | 1.1820 μs | 0.0648 μs |  1.86 |    0.01 | 0.0153 |      - |   2.33 KB |        1.78 |
