```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error       | StdDev     | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|------------:|-----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.539 μs |   4.0242 μs |  0.2206 μs |  1.00 |    0.02 |    5 |  0.2594 | 0.1221 |    4697 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.284 μs |   3.8236 μs |  0.2096 μs |  0.98 |    0.02 |    5 |  0.1984 | 0.0610 |    3568 B |        0.76 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.781 μs |   0.0552 μs |  0.0030 μs |  0.24 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.11 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.529 μs |   0.0499 μs |  0.0027 μs |  0.13 |    0.00 |    2 |  0.0229 |      - |     392 B |        0.08 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.888 μs |   0.3686 μs |  0.0202 μs |  0.42 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.22 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.132 μs |   0.0555 μs |  0.0030 μs |  0.10 |    0.00 |    1 |  0.0553 |      - |     936 B |        0.20 |
| &#39;Risk assessment: 100-record dataset&#39;     | 257.180 μs | 184.8226 μs | 10.1307 μs | 22.29 |    0.85 |    6 | 17.0898 | 0.4883 |  291296 B |       62.02 |
