```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.242 μs |  3.9517 μs | 0.2166 μs |  1.00 |    0.00 |    4 |  0.1984 | 0.0610 |    3472 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.069 μs |  3.0566 μs | 0.1675 μs |  0.98 |    0.02 |    4 |  0.2594 | 0.1221 |    4740 B |        1.37 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.484 μs |  0.2614 μs | 0.0143 μs |  0.31 |    0.01 |    2 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.810 μs |  0.0941 μs | 0.0052 μs |  0.16 |    0.00 |    1 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.721 μs |  0.1814 μs | 0.0099 μs |  0.60 |    0.01 |    3 |  0.0610 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.535 μs |  0.0704 μs | 0.0039 μs |  0.14 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 329.761 μs | 47.5208 μs | 2.6048 μs | 29.34 |    0.53 |    5 | 17.0898 | 0.4883 |  288512 B |       83.10 |
