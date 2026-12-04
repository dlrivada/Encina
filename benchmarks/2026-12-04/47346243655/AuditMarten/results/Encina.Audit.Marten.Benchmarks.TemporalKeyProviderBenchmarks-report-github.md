```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.70GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   156.10 ns |   5.042 ns |  0.276 ns |  1.06 |    0.01 |    2 | 0.0124 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    93.82 ns |  13.191 ns |  0.723 ns |  0.64 |    0.01 |    1 | 0.0041 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,989.83 ns | 349.886 ns | 19.178 ns | 20.35 |    0.19 |    3 | 0.0954 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,956.36 ns | 710.357 ns | 38.937 ns | 20.12 |    0.28 |    3 | 0.0305 | 0.0267 |     832 B |        2.48 |
| GetExistingKey         | 12          |   146.96 ns |  23.372 ns |  1.281 ns |  1.00 |    0.00 |    2 | 0.0134 |      - |     336 B |        1.00 |
