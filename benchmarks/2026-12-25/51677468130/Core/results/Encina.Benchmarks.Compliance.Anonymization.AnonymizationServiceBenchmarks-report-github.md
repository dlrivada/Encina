```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean         | Error       | StdDev      | Median       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,014.0 ns |   259.26 ns |   371.83 ns |   7,942.6 ns |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,992.2 ns |   255.17 ns |   365.96 ns |   7,870.0 ns |  1.00 |    0.06 |    5 | 0.0305 | 0.0153 |    2888 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,878.8 ns |     4.29 ns |     6.15 ns |   1,880.5 ns |  0.23 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,116.6 ns |     2.69 ns |     4.03 ns |   1,116.1 ns |  0.14 |    0.01 |    2 | 0.0038 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,360.4 ns |     8.79 ns |    13.15 ns |   3,362.2 ns |  0.42 |    0.02 |    4 | 0.0114 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     830.4 ns |     4.08 ns |     6.11 ns |     828.8 ns |  0.10 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 241,374.4 ns | 2,849.30 ns | 4,176.46 ns | 239,187.2 ns | 30.18 |    1.44 |    6 | 3.4180 |      - |  288512 B |      102.75 |
