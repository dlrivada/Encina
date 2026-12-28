```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   6,392.0 ns |  1,453.7 ns |    79.68 ns |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3399 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,349.2 ns |  7,496.1 ns |   410.89 ns |  1.15 |    0.06 |    5 |  0.1678 | 0.0839 |    2888 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,143.6 ns |    311.7 ns |    17.09 ns |  0.34 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,048.3 ns |    304.7 ns |    16.70 ns |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,755.0 ns |  1,042.7 ns |    57.15 ns |  0.59 |    0.01 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     715.4 ns |    701.2 ns |    38.43 ns |  0.11 |    0.01 |    1 |  0.0544 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 184,678.9 ns | 26,131.7 ns | 1,432.37 ns | 28.90 |    0.37 |    6 | 17.0898 | 0.4883 |  288512 B |       84.88 |
