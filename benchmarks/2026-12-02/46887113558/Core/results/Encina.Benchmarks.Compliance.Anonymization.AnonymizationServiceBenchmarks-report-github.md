```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.715 μs |  1.4436 μs | 0.0791 μs |  1.00 |    0.00 |    5 |  0.2441 | 0.1068 |    4670 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.052 μs |  7.5854 μs | 0.4158 μs |  1.04 |    0.04 |    5 |  0.1984 | 0.0610 |    3544 B |        0.76 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.716 μs |  0.2872 μs | 0.0157 μs |  0.31 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.11 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.431 μs |  0.1482 μs | 0.0081 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.08 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.704 μs |  0.3891 μs | 0.0213 μs |  0.54 |    0.00 |    4 |  0.0610 |      - |    1048 B |        0.22 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.113 μs |  0.3499 μs | 0.0192 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.20 |
| &#39;Risk assessment: 100-record dataset&#39;     | 238.394 μs | 58.2644 μs | 3.1937 μs | 27.35 |    0.38 |    6 | 17.0898 | 0.4883 |  288512 B |       61.78 |
