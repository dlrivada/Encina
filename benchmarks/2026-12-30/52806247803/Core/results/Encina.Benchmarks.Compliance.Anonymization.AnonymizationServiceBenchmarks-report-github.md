```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,497.3 ns | 5,767.08 ns | 316.11 ns |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    3979 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,785.4 ns | 7,287.84 ns | 399.47 ns |  1.04 |    0.06 |    5 | 0.0305 | 0.0153 |    2872 B |        0.72 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,930.0 ns |   324.73 ns |  17.80 ns |  0.26 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,149.4 ns |    42.00 ns |   2.30 ns |  0.15 |    0.01 |    2 | 0.0038 |      - |     384 B |        0.10 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,477.8 ns |   195.90 ns |  10.74 ns |  0.46 |    0.02 |    4 | 0.0114 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     866.3 ns |    95.94 ns |   5.26 ns |  0.12 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 254,117.8 ns | 7,616.92 ns | 417.51 ns | 33.93 |    1.21 |    6 | 3.4180 |      - |  288512 B |       72.51 |
