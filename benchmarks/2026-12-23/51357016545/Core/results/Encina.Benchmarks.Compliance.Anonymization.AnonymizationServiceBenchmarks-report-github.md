```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.481 μs |  5.6594 μs | 0.3102 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3399 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.657 μs |  4.3270 μs | 0.2372 μs |  1.02 |    0.03 |    5 |  0.1831 | 0.1068 |    3463 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.382 μs |  0.3703 μs | 0.0203 μs |  0.32 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.799 μs |  0.0176 μs | 0.0010 μs |  0.17 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.049 μs |  0.6925 μs | 0.0380 μs |  0.58 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.389 μs |  0.0208 μs | 0.0011 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 332.428 μs | 61.9532 μs | 3.3959 μs | 31.73 |    0.86 |    6 | 17.0898 | 0.4883 |  288512 B |       84.88 |
