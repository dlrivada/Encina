```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.812 μs |  2.2718 μs | 0.1245 μs |  1.00 |    0.00 |    5 |  0.1984 | 0.0610 |    3472 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.642 μs |  2.3101 μs | 0.1266 μs |  0.98 |    0.02 |    5 |  0.1984 | 0.0610 |    3544 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.925 μs |  0.3157 μs | 0.0173 μs |  0.33 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.445 μs |  0.2021 μs | 0.0111 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.730 μs |  0.7169 μs | 0.0393 μs |  0.54 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.088 μs |  0.1069 μs | 0.0059 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 237.614 μs | 37.5668 μs | 2.0592 μs | 26.97 |    0.38 |    6 | 17.0898 | 0.4883 |  288512 B |       83.10 |
