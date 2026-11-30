```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  13.734 μs |  4.9088 μs | 0.2691 μs |  1.00 |    0.00 |    4 |  0.2289 | 0.1068 |    4082 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  13.323 μs |  2.7895 μs | 0.1529 μs |  0.97 |    0.02 |    4 |  0.1984 | 0.0610 |    3568 B |        0.87 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.570 μs |  0.2902 μs | 0.0159 μs |  0.26 |    0.00 |    2 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   2.008 μs |  0.0284 μs | 0.0016 μs |  0.15 |    0.00 |    1 |  0.0229 |      - |     392 B |        0.10 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.508 μs |  0.5018 μs | 0.0275 μs |  0.47 |    0.01 |    3 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.765 μs |  0.0814 μs | 0.0045 μs |  0.13 |    0.00 |    1 |  0.0553 |      - |     936 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 337.252 μs | 42.6641 μs | 2.3386 μs | 24.56 |    0.44 |    5 | 17.0898 | 0.4883 |  291296 B |       71.36 |
