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
| &#39;Tokenize: UUID format&#39;                   |   9.457 μs |  1.9447 μs | 0.1066 μs |  1.00 |    0.00 |    5 |  0.2441 | 0.0916 |    4667 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.938 μs |  0.7171 μs | 0.0393 μs |  0.95 |    0.01 |    5 |  0.2594 | 0.1221 |    4745 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.734 μs |  0.7291 μs | 0.0400 μs |  0.29 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.11 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.427 μs |  0.0916 μs | 0.0050 μs |  0.15 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.08 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.748 μs |  0.6772 μs | 0.0371 μs |  0.50 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.22 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.144 μs |  0.4576 μs | 0.0251 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.20 |
| &#39;Risk assessment: 100-record dataset&#39;     | 245.623 μs | 32.1063 μs | 1.7599 μs | 25.97 |    0.30 |    6 | 17.0898 | 0.4883 |  288512 B |       61.82 |
