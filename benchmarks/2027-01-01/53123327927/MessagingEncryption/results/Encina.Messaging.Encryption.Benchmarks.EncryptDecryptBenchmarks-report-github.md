```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.989 μs | 0.0321 μs | 0.0191 μs |  1.06 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 18.549 μs | 0.3447 μs | 0.2280 μs |  3.29 |    0.04 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.053 μs | 0.0258 μs | 0.0171 μs |  0.90 |    0.01 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 14.870 μs | 0.1421 μs | 0.0940 μs |  2.64 |    0.02 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.490 μs | 0.0169 μs | 0.0112 μs |  0.80 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  5.639 μs | 0.0490 μs | 0.0324 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     | 10.286 μs | 0.0604 μs | 0.0400 μs |  1.82 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
|                 |            |                |             |           |           |           |       |         |         |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  6.307 μs | 0.7891 μs | 0.0433 μs |  1.13 |    0.01 |  0.2518 |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 18.469 μs | 1.0354 μs | 0.0568 μs |  3.31 |    0.01 | 11.7493 | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.822 μs | 0.1409 μs | 0.0077 μs |  0.86 |    0.00 |  0.1755 |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 14.682 μs | 1.2417 μs | 0.0681 μs |  2.63 |    0.01 |  7.8735 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  4.491 μs | 0.0608 μs | 0.0033 μs |  0.80 |    0.00 |  0.0610 |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  5.583 μs | 0.1252 μs | 0.0069 μs |  1.00 |    0.00 |  0.0763 |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           | 10.890 μs | 0.6088 μs | 0.0334 μs |  1.95 |    0.01 |  0.1373 |   2.33 KB |        1.78 |
