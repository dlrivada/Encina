```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.181 μs |  2.1671 μs | 0.1188 μs |  1.00 |    0.00 |    5 |  0.2289 | 0.0916 |    4071 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.712 μs |  2.7160 μs | 0.1489 μs |  0.96 |    0.01 |    5 |  0.2289 | 0.0916 |    4143 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.621 μs |  0.3502 μs | 0.0192 μs |  0.32 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.870 μs |  0.0133 μs | 0.0007 μs |  0.17 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.09 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.316 μs |  0.6634 μs | 0.0364 μs |  0.56 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.401 μs |  0.2082 μs | 0.0114 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 311.177 μs | 51.5616 μs | 2.8263 μs | 27.83 |    0.34 |    6 | 17.0898 | 0.4883 |  288512 B |       70.87 |
