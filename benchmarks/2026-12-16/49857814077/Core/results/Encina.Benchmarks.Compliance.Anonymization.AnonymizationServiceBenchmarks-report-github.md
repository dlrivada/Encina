```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.775 μs |  5.8909 μs | 0.3229 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.1068 |    3393 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.947 μs |  1.5977 μs | 0.0876 μs |  1.02 |    0.03 |    5 |  0.1831 | 0.0916 |    3470 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.678 μs |  0.1892 μs | 0.0104 μs |  0.34 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.721 μs |  0.0442 μs | 0.0024 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.194 μs |  0.1101 μs | 0.0060 μs |  0.58 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.366 μs |  0.0872 μs | 0.0048 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 329.332 μs | 40.0648 μs | 2.1961 μs | 30.58 |    0.82 |    6 | 17.0898 | 0.4883 |  288512 B |       85.03 |
