```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,809.6 ns |  2,432.8 ns |   133.35 ns |  1.00 |    0.00 |    5 |  0.1678 | 0.0839 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,449.4 ns |  5,225.8 ns |   286.44 ns |  0.95 |    0.03 |    5 |  0.1678 | 0.0763 |    2872 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,207.5 ns |    411.1 ns |    22.53 ns |  0.28 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,098.1 ns |    139.8 ns |     7.66 ns |  0.14 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,763.3 ns |    118.4 ns |     6.49 ns |  0.48 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     730.6 ns |    118.5 ns |     6.50 ns |  0.09 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 191,635.4 ns | 54,496.2 ns | 2,987.12 ns | 24.54 |    0.49 |    6 | 17.0898 | 0.4883 |  288512 B |      102.75 |
