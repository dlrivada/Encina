```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.831 μs | 0.1358 μs | 0.0898 μs |  1.10 |    0.03 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 10.666 μs | 0.2068 μs | 0.1230 μs |  2.43 |    0.05 | 11.7645 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  3.751 μs | 0.1007 μs | 0.0600 μs |  0.86 |    0.02 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     |  9.011 μs | 0.4191 μs | 0.2772 μs |  2.06 |    0.07 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.598 μs | 0.0902 μs | 0.0472 μs |  0.82 |    0.02 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.383 μs | 0.1389 μs | 0.0827 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  7.862 μs | 0.1890 μs | 0.1125 μs |  1.79 |    0.04 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  4.627 μs | 3.1193 μs | 0.1710 μs |  1.04 |    0.06 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 10.754 μs | 1.4670 μs | 0.0804 μs |  2.42 |    0.11 | 11.7645 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  3.809 μs | 3.6643 μs | 0.2009 μs |  0.86 |    0.06 |  0.1793 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           |  8.749 μs | 6.7990 μs | 0.3727 μs |  1.97 |    0.11 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  3.564 μs | 1.4235 μs | 0.0780 μs |  0.80 |    0.04 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  4.454 μs | 4.2008 μs | 0.2303 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  8.218 μs | 5.9504 μs | 0.3262 μs |  1.85 |    0.10 |  0.1373 |   2.33 KB |        1.78 |
