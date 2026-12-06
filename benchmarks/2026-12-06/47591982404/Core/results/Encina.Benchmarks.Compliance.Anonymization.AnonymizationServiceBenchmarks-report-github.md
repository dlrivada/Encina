```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9.797 μs | 0.3099 μs | 0.4444 μs |  1.00 |    0.00 |    5 |  0.1984 | 0.0610 |    3480 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.857 μs | 0.2478 μs | 0.3308 μs |  1.01 |    0.05 |    5 |  0.1984 | 0.0610 |    3560 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.826 μs | 0.0722 μs | 0.1081 μs |  0.29 |    0.02 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.448 μs | 0.0349 μs | 0.0522 μs |  0.15 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.724 μs | 0.0201 μs | 0.0289 μs |  0.48 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.094 μs | 0.0040 μs | 0.0055 μs |  0.11 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 240.227 μs | 0.9139 μs | 1.3679 μs | 24.57 |    1.06 |    6 | 17.0898 | 0.4883 |  288512 B |       82.91 |
