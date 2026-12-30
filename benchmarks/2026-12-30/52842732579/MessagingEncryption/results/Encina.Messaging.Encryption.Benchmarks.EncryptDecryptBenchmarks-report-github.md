```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method          | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|---------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Encrypt_Medium  | Job-YFEFPZ | 10             | Default     |  5.056 μs |  0.0259 μs | 0.0171 μs |  1.09 |    0.00 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | Job-YFEFPZ | 10             | Default     | 27.104 μs |  1.2051 μs | 0.7971 μs |  5.86 |    0.16 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | Job-YFEFPZ | 10             | Default     |  4.082 μs |  0.0091 μs | 0.0054 μs |  0.88 |    0.00 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | Job-YFEFPZ | 10             | Default     | 20.258 μs |  0.8416 μs | 0.5567 μs |  4.38 |    0.11 | 1.5564 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | Job-YFEFPZ | 10             | Default     |  3.728 μs |  0.0172 μs | 0.0114 μs |  0.81 |    0.00 | 0.0114 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | Job-YFEFPZ | 10             | Default     |  4.626 μs |  0.0095 μs | 0.0050 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | Job-YFEFPZ | 10             | Default     |  8.490 μs |  0.0074 μs | 0.0039 μs |  1.84 |    0.00 | 0.0153 |      - |   2.33 KB |        1.78 |
|                 |            |                |             |           |            |           |       |         |        |        |           |             |
| Encrypt_Medium  | ShortRun   | 3              | 1           |  5.067 μs |  0.0328 μs | 0.0018 μs |  1.10 |    0.00 | 0.0458 |      - |   4.19 KB |        3.21 |
| Encrypt_Large   | ShortRun   | 3              | 1           | 26.316 μs | 42.2697 μs | 2.3169 μs |  5.73 |    0.44 | 2.3499 |      - | 193.19 KB |      148.07 |
| Decrypt_Medium  | ShortRun   | 3              | 1           |  4.073 μs |  0.3491 μs | 0.0191 μs |  0.89 |    0.00 | 0.0305 |      - |   2.95 KB |        2.26 |
| Decrypt_Large   | ShortRun   | 3              | 1           | 22.020 μs |  1.7342 μs | 0.0951 μs |  4.80 |    0.03 | 1.5564 | 0.1831 | 128.95 KB |       98.83 |
| Decrypt_Short   | ShortRun   | 3              | 1           |  3.715 μs |  0.0910 μs | 0.0050 μs |  0.81 |    0.00 | 0.0114 |      - |   1.02 KB |        0.78 |
| Encrypt_Short   | ShortRun   | 3              | 1           |  4.591 μs |  0.3780 μs | 0.0207 μs |  1.00 |    0.00 | 0.0153 |      - |    1.3 KB |        1.00 |
| Roundtrip_Short | ShortRun   | 3              | 1           |  8.428 μs |  0.0805 μs | 0.0044 μs |  1.84 |    0.01 | 0.0153 |      - |   2.33 KB |        1.78 |
