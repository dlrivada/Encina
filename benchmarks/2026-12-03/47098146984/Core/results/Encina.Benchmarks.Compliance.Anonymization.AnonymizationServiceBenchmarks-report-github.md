```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.914 μs |  1.7118 μs | 0.0938 μs |  1.00 |    0.00 |    5 |  0.1984 | 0.0610 |    3472 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.146 μs | 10.7251 μs | 0.5879 μs |  1.03 |    0.06 |    5 |  0.2594 | 0.1373 |    4725 B |        1.36 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.741 μs |  0.9535 μs | 0.0523 μs |  0.31 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.408 μs |  0.0970 μs | 0.0053 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.689 μs |  0.4430 μs | 0.0243 μs |  0.53 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.078 μs |  0.1985 μs | 0.0109 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 245.534 μs | 22.2058 μs | 1.2172 μs | 27.55 |    0.28 |    6 | 17.0898 | 0.4883 |  288512 B |       83.10 |
