```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.58GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|-----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  14.084 μs | 0.3308 μs | 0.4638 μs |  13.913 μs |  1.00 |    0.05 |    5 |  0.1984 | 0.0610 |    3504 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  14.780 μs | 0.4357 μs | 0.6249 μs |  14.667 μs |  1.05 |    0.05 |    5 |  0.2136 | 0.0763 |    3584 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.679 μs | 0.0066 μs | 0.0097 μs |   3.676 μs |  0.26 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   2.051 μs | 0.0078 μs | 0.0115 μs |   2.050 μs |  0.15 |    0.00 |    2 |  0.0229 |      - |     392 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.884 μs | 0.1360 μs | 0.1993 μs |   7.030 μs |  0.49 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.708 μs | 0.0082 μs | 0.0116 μs |   1.712 μs |  0.12 |    0.00 |    1 |  0.0553 |      - |     936 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 333.935 μs | 1.7406 μs | 2.6052 μs | 333.806 μs | 23.73 |    0.77 |    6 | 17.0898 | 0.4883 |  291296 B |       83.13 |
