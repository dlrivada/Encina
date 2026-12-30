```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.717 μs |  3.0723 μs | 0.1684 μs |  1.00 |    0.00 |    5 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.915 μs |  6.8497 μs | 0.3755 μs |  1.02 |    0.03 |    5 |  0.2136 | 0.1221 |    4070 B |        1.45 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.668 μs |  0.0133 μs | 0.0007 μs |  0.34 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.794 μs |  0.8385 μs | 0.0460 μs |  0.17 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.404 μs |  2.9808 μs | 0.1634 μs |  0.60 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.441 μs |  0.3745 μs | 0.0205 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 340.351 μs | 70.8604 μs | 3.8841 μs | 31.76 |    0.54 |    6 | 17.0898 | 0.4883 |  288512 B |      103.04 |
