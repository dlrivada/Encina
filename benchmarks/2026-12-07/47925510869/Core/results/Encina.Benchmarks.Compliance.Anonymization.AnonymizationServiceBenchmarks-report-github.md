```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.695 μs |  6.7722 μs | 0.3712 μs |  1.00 |    0.00 |    5 |  0.2289 | 0.0916 |    4062 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.791 μs |  2.0852 μs | 0.1143 μs |  1.01 |    0.03 |    5 |  0.2289 | 0.0916 |    4143 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.486 μs |  0.1487 μs | 0.0082 μs |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.824 μs |  0.3423 μs | 0.0188 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.09 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.285 μs |  0.5246 μs | 0.0288 μs |  0.54 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.459 μs |  0.1435 μs | 0.0079 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 331.976 μs | 20.9889 μs | 1.1505 μs | 28.40 |    0.77 |    6 | 17.0898 | 0.4883 |  288512 B |       71.03 |
