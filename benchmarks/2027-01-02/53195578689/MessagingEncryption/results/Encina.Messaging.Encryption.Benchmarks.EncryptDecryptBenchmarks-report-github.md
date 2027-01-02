```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.159 μs | 0.0343 μs | 0.0227 μs |  1.10 |    0.00 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 19.705 μs | 0.3455 μs | 0.2056 μs |  3.52 |    0.04 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.161 μs | 0.0207 μs | 0.0123 μs |  0.92 |    0.00 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 14.873 μs | 0.2006 μs | 0.1194 μs |  2.66 |    0.02 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.570 μs | 0.0208 μs | 0.0137 μs |  0.82 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.600 μs | 0.0164 μs | 0.0108 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 10.909 μs | 0.1619 μs | 0.1071 μs |  1.95 |    0.02 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  6.177 μs | 0.4829 μs | 0.0265 μs |  1.08 |    0.02 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 19.290 μs | 1.3065 μs | 0.0716 μs |  3.38 |    0.07 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.900 μs | 0.6467 μs | 0.0354 μs |  0.86 |    0.02 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 15.463 μs | 1.3718 μs | 0.0752 μs |  2.71 |    0.06 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  4.543 μs | 0.3332 μs | 0.0183 μs |  0.80 |    0.02 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  5.710 μs | 2.6218 μs | 0.1437 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 10.266 μs | 0.3447 μs | 0.0189 μs |  1.80 |    0.04 |  0.1373 |   2.33 KB |        1.78 |
