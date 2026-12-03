```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.09 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,406.0 ns | 4,703.48 ns | 257.81 ns |  1.00 |    0.00 |    5 | 0.0381 | 0.0305 |    3480 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,169.9 ns | 2,751.34 ns | 150.81 ns |  0.85 |    0.03 |    5 | 0.0305 | 0.0153 |    3544 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,928.9 ns |    89.55 ns |   4.91 ns |  0.23 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,174.2 ns |    68.57 ns |   3.76 ns |  0.14 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,477.7 ns |   159.84 ns |   8.76 ns |  0.41 |    0.01 |    4 | 0.0114 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     892.8 ns |    10.53 ns |   0.58 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 239,438.0 ns | 5,698.57 ns | 312.36 ns | 28.50 |    0.77 |    6 | 3.4180 |      - |  288512 B |       82.91 |
