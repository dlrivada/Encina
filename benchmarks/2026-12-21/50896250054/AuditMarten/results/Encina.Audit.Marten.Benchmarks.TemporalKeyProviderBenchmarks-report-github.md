```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   119.15 ns |  22.593 ns |  1.238 ns |  0.91 |    0.01 |    2 | 0.0124 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    95.44 ns |  25.679 ns |  1.408 ns |  0.73 |    0.01 |    1 | 0.0063 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,686.81 ns |  78.776 ns |  4.318 ns | 20.60 |    0.07 |    3 | 0.0954 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,968.96 ns | 820.574 ns | 44.978 ns | 22.76 |    0.31 |    3 | 0.0305 | 0.0267 |     832 B |        2.48 |
| GetExistingKey         | 12          |   130.44 ns |   7.879 ns |  0.432 ns |  1.00 |    0.00 |    2 | 0.0134 |      - |     336 B |        1.00 |
