```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.157 μs | 0.0253 μs | 0.0167 μs |  1.03 |    0.00 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 20.202 μs | 1.2335 μs | 0.8159 μs |  3.38 |    0.13 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.928 μs | 0.0190 μs | 0.0126 μs |  0.82 |    0.00 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 15.876 μs | 1.0406 μs | 0.6883 μs |  2.66 |    0.11 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.595 μs | 0.0309 μs | 0.0204 μs |  0.77 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.975 μs | 0.0376 μs | 0.0197 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 10.290 μs | 0.0573 μs | 0.0341 μs |  1.72 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  6.148 μs | 0.1471 μs | 0.0081 μs |  1.09 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 20.775 μs | 2.5684 μs | 0.1408 μs |  3.67 |    0.03 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  5.215 μs | 0.1533 μs | 0.0084 μs |  0.92 |    0.00 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 16.843 μs | 0.3962 μs | 0.0217 μs |  2.97 |    0.01 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  4.554 μs | 0.2139 μs | 0.0117 μs |  0.80 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  5.666 μs | 0.5355 μs | 0.0294 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 10.304 μs | 0.2905 μs | 0.0159 μs |  1.82 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
