```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  8.370 μs | 0.1130 μs | 0.0591 μs |  1.13 |    0.01 |  0.2441 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 36.156 μs | 0.6978 μs | 0.4616 μs |  4.87 |    0.06 | 11.7188 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  6.552 μs | 0.0629 μs | 0.0374 μs |  0.88 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 29.679 μs | 0.3222 μs | 0.1917 μs |  4.00 |    0.03 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.974 μs | 0.0609 μs | 0.0403 μs |  0.80 |    0.01 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  7.427 μs | 0.0358 μs | 0.0237 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 13.926 μs | 0.0524 μs | 0.0347 μs |  1.87 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  8.109 μs | 1.5905 μs | 0.0872 μs |  1.11 |    0.01 |  0.2441 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 34.846 μs | 5.0424 μs | 0.2764 μs |  4.76 |    0.03 | 11.7188 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  6.524 μs | 0.9573 μs | 0.0525 μs |  0.89 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 29.331 μs | 1.7090 μs | 0.0937 μs |  4.00 |    0.01 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  6.242 μs | 1.2884 μs | 0.0706 μs |  0.85 |    0.01 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  7.327 μs | 0.2362 μs | 0.0129 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 13.879 μs | 1.2957 μs | 0.0710 μs |  1.89 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
