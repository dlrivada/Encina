```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,312.0 ns | 3,980.99 ns | 218.21 ns |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,445.4 ns | 3,237.65 ns | 177.47 ns |  1.02 |    0.03 |    5 | 0.0305 | 0.0229 |    2888 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,887.9 ns |    33.00 ns |   1.81 ns |  0.26 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,122.0 ns |    20.16 ns |   1.10 ns |  0.15 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,407.2 ns |    31.46 ns |   1.72 ns |  0.47 |    0.01 |    4 | 0.0114 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     825.7 ns |    20.28 ns |   1.11 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 241,252.8 ns | 7,173.72 ns | 393.22 ns | 33.01 |    0.86 |    6 | 3.4180 |      - |  288512 B |      103.04 |
