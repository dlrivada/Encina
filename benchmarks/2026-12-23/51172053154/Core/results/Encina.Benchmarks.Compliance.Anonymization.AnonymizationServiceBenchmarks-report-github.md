```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.995 μs |  8.4770 μs | 0.4647 μs |  1.00 |    0.00 |    4 |  0.1526 | 0.0763 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.533 μs |  5.8214 μs | 0.3191 μs |  1.05 |    0.05 |    4 |  0.1678 | 0.0763 |    2872 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.468 μs |  0.5078 μs | 0.0278 μs |  0.32 |    0.01 |    2 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.780 μs |  0.0985 μs | 0.0054 μs |  0.16 |    0.01 |    1 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.122 μs |  0.1507 μs | 0.0083 μs |  0.56 |    0.02 |    3 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.530 μs |  0.1126 μs | 0.0062 μs |  0.14 |    0.01 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 336.635 μs | 20.7242 μs | 1.1360 μs | 30.65 |    1.13 |    5 | 17.0898 | 0.4883 |  288512 B |      103.04 |
